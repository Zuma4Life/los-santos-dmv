using System;
using System.Linq;
using Rage;
using Color=System.Drawing.Color;
public static partial class EntryPoint {
 static int previewAngle,previewBegan;
 static int portrait=-1,deskAt,rowAt,shownRow=-1,previewIndex=-1,previewCam;
 static float slideFrom;
 static Vehicle previewCar;
 static Rage.Object previewRoof;
 static Rage.Object[] previews=new Rage.Object[6];
 static readonly Color gold=Color.FromArgb(255,183,64);
 static void ClearPreview(){
  ClearDecals(sampleDecals);
  previewReturn=0;
  if(previewCam!=0){if(hallCam==0)N.RENDER_SCRIPT_CAMS(false,false,0,true,false);else N.SET_CAM_ACTIVE(hallCam,true);N.DESTROY_CAM(previewCam,false);previewCam=0;}
  for(int i=0;i<previews.Length;i++){
   if(Alive(previews[i])){N.DETACH_ENTITY(previews[i],false,false);previews[i].Delete();}
   previews[i]=null;
  }
  if(Alive(previewRoof)){N.DETACH_ENTITY(previewRoof,false,false);previewRoof.Delete();}
  if(Alive(previewCar)&&!borrowed)previewCar.Delete();
  borrowed=false;
  previewRoof=null;previewCar=null;previewIndex=-1;
 }
 static void CloseDesk(bool blend=false){
  ClearPreview();EndHall(blend);
  if(portrait>=0){N.UNREGISTER_PEDHEADSHOT(portrait);portrait=-1;}
  shownRow=-1;
 }
 static float Ease(int start,int duration){
  float t=Math.Max(0,Math.Min(1f,(Now-start)/(float)duration));return t*t*(3-2*t);
 }
 static float Highlight(){return slideFrom+(shownRow-slideFrom)*Ease(rowAt,115);}
 static void Preview(){
  if(previewIndex==model&&Alive(previewCar)){
   if(previewReturn!=0&&previewCam!=0&&hallCam!=0){
    previewReturn=0;N.SET_CAM_ACTIVE(previewCam,true);
   }
   return;
  }
  ClearPreview();previewIndex=model;
  Vector3 bay=Vector3.Zero;float yaw=0;
  if(!availableCars[model]||!N.IS_MODEL_A_VEHICLE<bool>(new Model(models[model]).Hash)||!DeskBay(out bay,out yaw))return;
  if(inspecting<0){
   previewCar=lineup[0].vehicle;borrowed=true;
  }else{
  previewCar=new Vehicle(new Model(models[model]),bay,yaw);
  previewCar.IsPersistent=true;
  N.SET_VEHICLE_ON_GROUND_PROPERLY(previewCar,5f);
  N.SET_VEHICLE_DOORS_LOCKED(previewCar,2);
  N.FREEZE_ENTITY_POSITION(previewCar,true);
  previewCar.IsCollisionEnabled=false;
  if(custom){
   Dress(previewCar,sampleDecals,model);
   if(glassAvailable&&PrepareKit()){
    var f=Array.ConvertAll(System.IO.File.ReadAllText(DimPath).Trim().Split(' '),x=>float.Parse(x,System.Globalization.CultureInfo.InvariantCulture));
    var rig=new MirrorRig(previewCar);
    if(inspecting<0)for(int i=0;i<3;i++){
     var part=previews[i]=new Rage.Object(new Model(kitNames[i]),bay);
     part.IsPersistent=true;part.IsCollisionEnabled=false;
     var cup=previews[i+3]=new Rage.Object(new Model(kitNames[i+4]),bay);
     cup.IsPersistent=true;cup.IsCollisionEnabled=false;
     float a=BaseYaw(i);
     var mount=new Vector3((i==1?-1:1)*f[i*3],f[i*3+1],f[i*3+2]);
     rig.Attach(cup,i,mount,0f,a);
     rig.Attach(part,i,mount,0f,a);
    }
    previewRoof=new Rage.Object(new Model("rt_roof"),bay);
    previewRoof.IsPersistent=true;previewRoof.IsCollisionEnabled=false;
    N.ATTACH_ENTITY_TO_ENTITY(previewRoof,previewCar,-1,0f,-.26f,RoofHeight(model,f[9]),0f,0f,0f,false,false,false,false,2,true);
    foreach(string name in kitNames)N.SET_MODEL_AS_NO_LONGER_NEEDED(new Model(name).Hash);
   }
  }
  }
  Vector3 eye=previewCar.GetOffsetPosition(new Vector3(-4.6f,5.1f,1.75f));
  previewCam=N.CREATE_CAM_WITH_PARAMS<int>("DEFAULT_SCRIPTED_CAMERA",eye.X,eye.Y,eye.Z,0f,0f,0f,38f,hallCam==0,2);
  N.POINT_CAM_AT_ENTITY(previewCam,previewCar,1.05f,1.05f,.32f,true);
  if(hallCam!=0)N.SET_CAM_ACTIVE(previewCam,true);
  else N.RENDER_SCRIPT_CAMS(true,true,280,true,false);
  previewBegan=Now;Game.LogTrivial("DMV preview "+model);
 }
 static void Details(string[] values){
  if(selection==2){
   if(Now-rowAt>220)Preview();
   if(Alive(previewCar)&&previewCam!=0){
    var p=new[]{new Vector3(-4.6f,5.1f,1.75f),new Vector3(-6.7f,0f,1.45f),new Vector3(4.6f,-5.1f,1.64f),new Vector3(-.405f,-.23f,.57f)}[previewAngle];
    var eye=previewCar.GetOffsetPosition(p);
    N.SET_CAM_COORD(previewCam,eye.X,eye.Y,eye.Z);
    N.SET_CAM_FOV(previewCam,previewAngle==3?61f:42f+6f*(1-Ease(previewBegan,550)));
    N.POINT_CAM_AT_ENTITY(previewCam,previewCar,previewAngle==3?-.25f:0f,previewAngle==3?1f:0f,previewAngle==3?.41f:.25f,true);
   }
   Box(0,475,380,65,shade);Box(0,475,4,65,gold);
   Icon("dmvroute",0,10,485,44);
   Label(values[2],65,482,21,white);
   Label(!Alive(previewCar)?"Waiting for a clear bay":"R    "+new[]{"Front","Side","Rear","Cabin"}[previewAngle]+"    /    "+(custom?"Adjustable mirrors":"Factory mirrors"),65,511,16,white,297);
   return;
  }
  if(previewIndex!=-1)ReturnToHall();
  if(selection==1){
   if(practice)PracticeList();else CourseMap(values[1]);
   return;
  }
  if(selection!=0)return;
  if(portrait<0)portrait=N.REGISTER_PEDHEADSHOT<int>(me);
  Box(394,0,360,38,ink);Box(394,38,360,3,gold);
  Label("LOS SANTOS     /     DRIVER RECORD",406,9,16,white);
  Box(394,41,12,124,ink);Box(510,41,244,124,ink);
  Box(406,41,104,10,ink);Box(406,155,104,10,ink);
  string name=me.Model.Hash==new Model("player_one").Hash?"Franklin Clinton":me.Model.Hash==new Model("player_zero").Hash?"Michael De Santa":me.Model.Hash==new Model("player_two").Hash?"Trevor Philips":"Candidate";
  Label(name,525,53,21,white,217);
  Label(licensed?"LICENCED":"LEARNER",525,88,15,licensed?aqua:gold);
  Label(licensed?"Road test passed":"Road test pending",525,114,16,muted);
  if(portrait>=0&&N.IS_PEDHEADSHOT_READY<bool>(portrait)&&N.IS_PEDHEADSHOT_VALID<bool>(portrait)){
   string tx=N.GET_PEDHEADSHOT_TXD_STRING<string>(portrait);
   var r=Game.Resolution;
   N.DRAW_SPRITE(tx,tx,(x0+458*scale)/r.Width,(y0+103*scale)/r.Height,104*scale/r.Width,104*scale/r.Height,0f,255,255,255,255,false,0);
  }else Box(406,51,104,104,slate);
 }
 static void PracticeList(){
  Box(394,0,360,329,ink);Box(394,39,360,3,gold);
  Label("PRACTICE COURSES",407,10,16,white);
  RightText(CompletedCount+" / 5 COMPLETE",740,11,14,aqua,136);
  int hover=pad?-1:School.CourseHit(mx,my);
  for(int i=0;i<School.PracticeOrder.Length;i++){
   int id=School.PracticeOrder[i],y=42+31*i;
   bool active=id==course;
   if(active||id==hover)Box(394,y,360,31,active?white:slate);
   if(id==0)Box(394,y,4,31,gold);
   Label(School.Names[id],407,y+5,17,active?black:white,193);
   if(completedLessons[id])Medal(id,y,active);
   else RightText(School.Count(id)+" exercises",740,y+6,15,active?black:muted,123);
  }
  Label("Medals show your best completed score.",407,300,15,muted,334);
 }
 static void CourseMap(string name){
  Box(394,0,360,238,ink);Label(name,408,9,20,white);
  RightText(School.Count(course)+" EXERCISES",740,13,14,gold,121);
  Box(407,44,334,135,slate);
  if(circuit){
   Box(457,67,227,88,aqua);Box(467,77,207,68,slate);
   for(int j=0;j<20;j++){double a=j*Math.PI/10;Box(570+29*(float)Math.Cos(a),70+22*(float)Math.Sin(a),10,9,white);}
  }else if(yard){
   for(int j=0;j<7;j++)Box(430+46*j,57,3,52,white);
   Box(430,57,279,3,white);Box(525,65,38,43,aqua);
   Box(434,138,115,6,aqua);Box(543,110,6,30,aqua);
  }else{
   for(int j=0;j<5;j++)Box(443+j*64,44,11,135,muted);
   for(int j=0;j<2;j++)Box(407,73+63*j,334,11,muted);
   Box(510,76,130,5,aqua);Box(510,76,5,66,aqua);Box(636,76,5,44,aqua);
  }
  Label(shortLesson?School.Detail[course]:circuit?"Gates, lane control and roundabouts":yard?"Parking, reversing and hill starts":"Turns and lane changes in traffic",407,186,16,white,330);
  Label(shortLesson?"Short lesson    /    Finish by parking":"Illustration only    /    Random order",407,209,14,muted);
 }
 static void Breakdown(){
  Box(394,0,356,249,ink);Box(394,0,356,3,gold);
  Label("EXAMINER FEEDBACK",409,15,17,white);
  string[] names={"Observation","Signalling","Speed and spacing","Vehicle control"};
  string[] tips={"Check mirrors and blind spots before moving.","Signal before changing direction.","Ease off early and leave a larger gap.","Practise smooth stops and lane positioning."};
  int[] loss=paper.Loss;
  for(int i=0;i<4;i++){
   Label(names[i],409,49+i*30,16,white);
   RightText(loss[i]>0?"-"+loss[i]:"0",734,49+i*30,16,loss[i]>0?red:muted,70);
  }
  Box(409,174,325,1,slate);
  Label("NEXT STEP",409,184,14,gold);
  string tip=loss.Max()>0?tips[Array.IndexOf(loss,loss.Max())]:paper.Critical!=null?"Retry in Practice to finish all exercises.":"Keep checking for traffic before every turn.";
  Label(tip,409,209,16,white,326);
 }
}
