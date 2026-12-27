using System;
using System.Windows.Forms;
public static partial class EntryPoint {
 static bool coach=true;
 static string lesson="",tip="";
 static void Tutorial(){
  lesson=tip="";
  if(!practice||phase<2||phase>4)return;
  if(Tap(Keys.F2))coach=!coach;
  if(!coach)return;
  if(phase==2){
   if(tuning>=0){
    lesson=mirrorNames[tuning]+(kitReady?" mirror    /    Arrow keys tilt the glass":" mirror    /    Enter to confirm");
    tip="Factory glass is fixed";
    if(kitReady)tip="Arrows   Tilt"+"     /     Enter   Save     Del   Reset";
    return;
   }
   int i=Rules.NextPrep(mask);
   if(i==8){lesson="Wait for the engine to start";return;}
   lesson=prep[i];

   tip=i==0?"T   Spoken lessons      F2   Hints      F3   Details      F10   Cancel":i==6?"Keep the brake pressed while selecting Drive":i==7?"Release S first. Keep the car stopped until the road is clear.":"";
   if(i>=1&&i<=3)tip="Glance at the mirror. Press Enter to confirm." ;
   return;
  }
  if(slow==0){
   if(mirror==0||Now-mirror>12000)lesson="Mouse   Look at the left mirror for a moment";
   else if(signal!=1)lesson="Press [ for left, ] for right or \\ to cancel.";
   else if(left==0||Now-left>8500)lesson="Mouse   Turn past the left window for a shoulder check";
   else if(Now-blinkAt<1200)lesson="Let the indicator flash before pulling away";
   else lesson="When clear, use W to move off. Steer with A and D. Brake with S.";
   return;
  }
  lesson=phase==3&&prompt=="Thank you. Continue driving safely."?"Continue safely. Choose your own route.":prompt;
  if(phase==4&&paper.Completed<deck.Length){
   int c=deck[paper.Completed];
   if(c==1||c==2)tip="Mouse   Left mirror     [   Signal left     Look over left shoulder";
   else if(c==-1||c==-2||c==4||c==5)tip=step>8||speed<1&&c==5?"G   Park     H   Parking brake     O   Engine off":"Mouse   Right mirror     ]   Signal right     Look over right shoulder";
   else if(c==3)tip=speed<1?"Distance saved. Move off only when clear.":"Follow the road through gentle bends. Stop for traffic.";
   else if(c==6)tip="S   Brake firmly";
   else if(c>=7&&c<=11)tip=gear<0?"S   Reverse     W   Brake     At rest hold S and tap G for Drive":"At rest hold S and tap R for Reverse or G for Drive";
   else tip="Y   Repeat     U   Defer if unsafe";
  }else if(!yard)tip="Mouse   Mirrors and blind spots     [ / ]   Signals     Y   Repeat";
  if(Now<noteEnd)tip=notice.Replace("~g~","").Replace("~r~","");
 }
}
