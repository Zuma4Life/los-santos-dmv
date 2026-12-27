using System;
public static class LaneRules {
 // GTA heading increases to the left. The car's right vector points in the opposite direction.
 public static int Shift(float forward,float right,float yaw,float peak,float roadTurn){
  if(Math.Abs(roadTurn)>4||forward<7||forward>65||Math.Abs(right)<2.65f||Math.Abs(right)>5.3f||
     Math.Abs(yaw)>5||peak<4||peak>26||Math.Abs(yaw)>peak-2)return 0;
  return right>0?-1:1;
 }
 public static bool TurnConflict(float x,float y,float z,float across,float ahead,float alignment){
  if(Math.Abs(z)>2||y<2||y>32||ahead>=-3||Math.Abs(x)>14||Math.Abs(alignment)>.75f)return false;
  float t=-(x*across+y*ahead)/(across*across+ahead*ahead);
  if(t<.3f||t>1.9f)return false;
  float dx=x+across*t,dy=y+ahead*t;
  return dx*dx+dy*dy<6.25f;
 }
 public static bool UnsafeGap(float across,float ahead,float dz,float alignment,float relative,float own){
  if(Math.Abs(across)<1.8f||Math.Abs(across)>5.2f||Math.Abs(dz)>2||alignment<.82f)return false;
  if(ahead>=-7&&ahead<=5.5f)return true;
  if(ahead< -7)return relative>1.5f&&(-ahead-4.5f)/relative<2.2f;
  return ahead<4.5f+own*.75f||relative< -2&&(ahead-4.5f)/(-relative)<1.8f;
 }
 public static bool LevelEdge(float first,float second,float inner,float outer,float offset=0){
  float slope=(second-first)/1.25f;
  return Math.Abs(slope)<.075f&&Math.Abs(inner-second-slope*(2.5f+offset))<.105f&&
   Math.Abs(outer-second-slope*(4f+offset))<.12f&&Math.Abs(outer-inner)<.12f;
 }
 public static bool InLane(float lateral,float height,float alignment){
  return Math.Abs(lateral)<1.45f&&Math.Abs(height)<3&&alignment>.95f;
 }
 public static bool Conflict(int must,int cmd){
  return must!=0&&cmd!=must&&cmd!=6;
 }
 public static int Exit(int must,float travel,float yaw,float forward,float lateral){
  // 0 unresolved, 1 complied, -1 clear violation. Wait through a wide turn.
  if(must==0||travel<9)return 0;
  if(yaw*must>=53&&yaw*must<=135)return 1;
  if(yaw*must<=-55||Math.Abs(yaw)>=150)return -1;
  if(forward>=13&&Math.Abs(yaw)<19&&Math.Abs(lateral)<5)return -1;
  return 0;
 }
}
