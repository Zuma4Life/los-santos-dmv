using System;
public static class SignRules {
 public static bool Facing(float ahead,float side,float height,float dot){
  return ahead>2&&ahead<=62&&side>1&&side<9&&Math.Abs(height)<3&&dot>.88f;
 }
 public static bool Verified(int observations,float first,float side,float direction){
  return observations>=2&&first>=13&&side>1&&side<7.5f&&direction>.93f;
 }
 public static int Kmh(int mph){return (int)Math.Round(mph*1.609344);}
 public static bool InZone(float distance,float headingDelta,bool changedRoad){
  return distance>=0&&distance<350&&Math.Abs(headingDelta)<52&&!changedRoad;
 }
 public static string Restriction(string code,float turn,float along,float side,bool markedWrong){
  if((code=="03a"||code=="03b")&&along< -5&&Math.Abs(turn)<20&&side>1&&side<7&&!markedWrong)return "Passed a no-entry sign";
  if(code=="03l"&&turn>=60&&turn<130)return "Prohibited left turn";
  if(code=="03m"&&Math.Abs(turn)>=150)return "Prohibited U-turn";
  return null;
 }
 public static bool CutAcross(bool crossing,int samples,float kmh,float along){
  return crossing&&samples>=2&&kmh>8&&along>=-6&&along<=2;
 }
}
