using System;
using Rage;
public static partial class EntryPoint {
 static int hallCam,previewReturn,returnUntil;
 static bool revealing;
 const int RiseMs=1450;
 static void OpenHall(){
  // The door faces the courtyard. The gameplay camera can still be at the previous location after fast travel.
  var end=office+new Vector3(3.25f,-6.45f,3.25f);
  hallCam=N.CREATE_CAM_WITH_PARAMS<int>("DEFAULT_SCRIPTED_CAMERA",end.X,end.Y,end.Z,0f,0f,0f,49f,true,2);
  if(hallCam!=0){
   N.POINT_CAM_AT_COORD(hallCam,office.X,office.Y,office.Z+5.6f);
   N.RENDER_SCRIPT_CAMS(true,true,RiseMs,true,false);
  }
  revealing=true;deskAt=Now+(hallCam==0?0:RiseMs-225);
  Game.LogTrivial("DMV entrance cam="+hallCam+" eye="+end);
 }
 static void HoldHall(){
  N.HIDE_HUD_AND_RADAR_THIS_FRAME();
  N.DISABLE_CONTROL_ACTION(0,30,true);N.DISABLE_CONTROL_ACTION(0,31,true);
  N.DISABLE_CONTROL_ACTION(0,21,true);N.DISABLE_CONTROL_ACTION(0,22,true);
  N.DISABLE_CONTROL_ACTION(0,23,true);
 }
 static void ReturnToHall(){
  if(previewCam!=0&&hallCam!=0&&previewReturn==0){
   N.SET_CAM_ACTIVE(hallCam,true);
   previewReturn=Now+100;
   Game.LogTrivial("DMV preview returning");
  }
  if(Now>=previewReturn)ClearPreview();
 }
 static void EndHall(bool blend){
  revealing=false;
  if(hallCam==0)return;
  N.RENDER_SCRIPT_CAMS(false,blend,blend?650:0,true,false);
  if(blend)returnUntil=Now+650;
  N.DESTROY_CAM(hallCam,false);hallCam=0;
  Game.LogTrivial("DMV entrance released blend="+blend);
 }
}
