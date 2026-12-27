using System;
internal static class ShopLayout {
 public const int Width=380,Top=158,Height=31;
 public static int Rows(bool practice){return practice?6:5;}
 public static int Tutorial(bool visual,bool spoken){return (visual?1:0)+(spoken?2:0);}
 public static bool Retry(float x,float y){return x>=0&&x<Width&&y>=421&&y<457;}
 public static int Hit(float x,float y,bool practice){
  return x>=0&&x<Width&&y>=Top&&y<Top+Height*Rows(practice)?(int)((y-Top)/Height):-1;
 }
 public static int Cycle(int index,int delta,int count){return ((index+delta)%count+count)%count;}
 public static int NextCar(int current,int delta,bool[] ready){
  int i=current;
  for(int j=0;j<ready.Length;j++){
   i=Cycle(i,Math.Sign(delta),ready.Length);
   if(ready[i])return i;
  }
  return current;
 }
 public static int Footer(float x,float y){
  if(y<808||y>=842)return 0;
  if(x>=1251&&x<1275)return -2;
  if(x>=1277&&x<1300)return 2;
  if(x>=1412&&x<1520)return 1;
  if(x>=1300&&x<1412)return -1;
  return 0;
 }
}

internal sealed class ShopInput {
 int previous,quietFrames=2;
 public void Suspend(){previous=0;quietFrames=2;}
 public int Update(int held){
  if(quietFrames>0){
   quietFrames=held==0?quietFrames-1:2;
   previous=held;
   return 0;
  }
  int presses=held & ~previous;
  previous=held;
  return presses;
 }
 public bool Ready {get{return quietFrames==0;}}
}
