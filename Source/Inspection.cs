using System;
using System.IO;
using Rage;
public static partial class EntryPoint {
 // Developer-only static reference shots for measuring factory mirror contours.
 static int inspectAt,priorModel,inspecting=-1;
 static string inspectShot;
 static void StopInspection(){
  if(inspecting<0)return;
  inspecting=-1;inspectShot=null;
  RemoveKit();car=null;ClearPreview();model=priorModel;
 }
 static bool InspectFit(float dist){
  if(dist>3||me.IsInAnyVehicle(false)){StopInspection();return false;}
  if(Now<inspectAt)return inspecting>=0;
  inspectAt=Now+350;
  var path=Asset("inspection.tmp");
  if(!File.Exists(path)){StopInspection();return false;}
  string line;
  try{line=File.ReadAllText(path).Trim();}catch(IOException){return inspecting>=0;}
  var a=line.Split(' ');
  int id,i,offset,show;
  if(a.Length!=4||!int.TryParse(a[0],out id)||id<0||id>4||id==1||!int.TryParse(a[1],out i)||i<0||i>2||!int.TryParse(a[2],out offset)||Math.Abs((long)offset)>30||!int.TryParse(a[3],out show)){StopInspection();return false;}
  if(inspecting!=id){
   StopInspection();CloseDesk();panelOpen=false;
   priorModel=model;model=id;inspecting=id;
   if(!PrepareKit()){StopInspection();return false;}
   Preview();if(!Alive(previewCar)){StopInspection();return false;}
   car=previewCar;
   if(Alive(previewRoof))N.SET_ENTITY_VISIBLE(previewRoof,false,false);
   LoadProfile();SpawnKit();MountGlass();
  }
  if(line==inspectShot){ReadFit(false);return true;}
  inspectShot=line;
  for(int j=0;j<kit.Length;j++)N.SET_ENTITY_VISIBLE(kit[j],show!=0,false);
  float x=i==0?0:i==1?-.92f:.92f,z=i==0?.66f:.44f,y=i==0?-.23f:-.14f;
  x+=offset*.01f;
  N.ATTACH_CAM_TO_ENTITY(previewCam,car,x,y,z,true);
  N.POINT_CAM_AT_ENTITY(previewCam,car,x,1f,z,true);
  N.SET_CAM_FOV(previewCam,38f);
  N.SET_CAM_NEAR_CLIP(previewCam,.08f);
  N.SET_CAM_DOF_STRENGTH(previewCam,0f);
  Game.LogTrivial("DMV inspection "+line);
  return true;
 }
}
