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
 static readonly string[] doors={"door_dside_f","door_pside_f","door_dside_r","door_pside_r"};
 static void ClearDecals(Rage.Object[] parts){
  for(int i=0;i<parts.Length;i++){
   var p=parts[i];parts[i]=null;
   if(Alive(p)){N.DETACH_ENTITY(p,false,false);p.Delete();}
  }
 }
 static void Dress(Vehicle target){
  N.SET_VEHICLE_COLOURS(target,111,111);
  N.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR(target,255,255,255);
  N.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR(target,255,255,255);
  N.SET_VEHICLE_DIRT_LEVEL(target,0f);
 }
}
