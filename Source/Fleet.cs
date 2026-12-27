using System;
using Rage;
public static partial class EntryPoint {
 static void DmvDestination(){
  desk=new Blip(office);
  N.SET_BLIP_SPRITE(desk,355);N.SET_BLIP_DISPLAY(desk,2);
  N.SET_BLIP_COLOUR(desk,unchecked((int)0x1DD5BFFF));
  N.SET_BLIP_SCALE(desk,.82f);N.SET_BLIP_PRIORITY(desk,7);
  desk.Name="Los Santos DMV";
 }
 static readonly Rage.Object[] decals=new Rage.Object[4],sampleDecals=new Rage.Object[4];
 static readonly string[] doors={"door_dside_f","door_pside_f","door_dside_r","door_pside_r"};
 static readonly string[] labels={"fl","fr","bl","br"};
 static void ClearDecals(Rage.Object[] parts){
  for(int i=0;i<parts.Length;i++){
   var p=parts[i];parts[i]=null;
   if(Alive(p)){N.DETACH_ENTITY(p,false,false);p.Delete();}
  }
 }
 static void Dress(Vehicle target,Rage.Object[] parts,int id){
  ClearDecals(parts);
  N.SET_VEHICLE_COLOURS(target,111,111);
  N.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR(target,255,255,255);
  N.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR(target,255,255,255);
  N.SET_VEHICLE_DIRT_LEVEL(target,0f);
  if(id==1)return;
  var hashes=Array.ConvertAll(labels,s=>new Model(models[id]+"_"+s).Hash);
  try{
   if(Array.Exists(hashes,h=>!N.IS_MODEL_IN_CDIMAGE<bool>(h)||!N.IS_MODEL_VALID<bool>(h))){
    Game.LogTrivial("DMV fleet panels unavailable for "+models[id]);return;
   }
   foreach(var hash in hashes)N.REQUEST_MODEL(hash);
   int deadline=Now+3000;
   while(Array.Exists(hashes,h=>!N.HAS_MODEL_LOADED<bool>(h))){
    if(Now>deadline||!Alive(target))return;
    GameFiber.Yield();
   }
   for(int i=0;i<4;i++){
    int bone=N.GET_ENTITY_BONE_INDEX_BY_NAME<int>(target,doors[i]);
    var offset=Vector3.Zero;
    if(bone>=0){
     var pivot=N.GET_WORLD_POSITION_OF_ENTITY_BONE<Vector3>(target,bone);
     offset=N.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS<Vector3>(target,pivot.X,pivot.Y,pivot.Z);
    }
    var part=parts[i]=new Rage.Object(new Model(hashes[i]),target.Position);
    part.IsPersistent=true;part.IsCollisionEnabled=false;
    N.ATTACH_ENTITY_TO_ENTITY(part,target,bone,-offset.X,-offset.Y,-offset.Z,0f,0f,0f,false,false,false,false,2,true);
    N.SET_ENTITY_COLLISION(part,false,false);N.SET_ENTITY_LOD_DIST(part,85);
    if(!N.IS_ENTITY_ATTACHED_TO_ENTITY<bool>(part,target))throw new Exception("Door panel attachment failed");
   }
   Game.LogTrivial("DMV fleet "+models[id]+" four side panels mounted");
  }catch(Exception ex){ClearDecals(parts);Game.LogTrivial("DMV livery unavailable "+ex.Message);}
  finally{foreach(var hash in hashes)N.SET_MODEL_AS_NO_LONGER_NEEDED(hash);}
 }
}
