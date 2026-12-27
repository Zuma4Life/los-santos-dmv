using System;
using System.Windows.Forms;
public static partial class EntryPoint {
 static int phase=2,tuning=-1,mask=0,mirror=0,signal=0,left=0,blinkAt=0,slow=0,step=8,gear=1,noteEnd=0,Now=8500;
 static float speed=0;
 static bool practice=true,kitReady=true,yard=false,toggle=false;
 static string prompt="Order",notice="Feedback";
 static string[] mirrorNames={"Centre","Left","Right"},prep={"J","I","K","L","B","O","G","H"};
 static string[] buttons=prep;
 static int[] deck={1};
 static Assessment paper=new Assessment();
 static bool Tap(Keys k){return toggle&&k==Keys.F2;}
 static int checks;
 static void Test(string wanted,string extra=""){
  Tutorial();
  if((wanted==""?lesson!="":!lesson.Contains(wanted))||!tip.Contains(extra))throw new Exception(lesson+" / "+tip);
  checks++;
 }
 public static void Main(){
  for(int i=0;i<8;i++){mask=(1<<i)-1;Test(prep[i]);}
  for(int i=0;i<3;i++){tuning=i;Test(mirrorNames[i],"Enter");}
  toggle=true;Test("");Test("Right");toggle=false;
  practice=false;Test("");practice=true;
  tuning=-1;phase=3;Test("left mirror");mirror=8000;Test("Press [");signal=1;Test("shoulder");left=8100;blinkAt=8000;Test("flash");Now=9800;Test("W to move");
  slow=1;phase=4;Test("Order","Left mirror");deck[0]=-1;Test("Order","Right mirror");
  deck[0]=7;Test("Order","Reverse");gear=-1;Test("Order","W   Brake");
  deck[0]=5;Test("Order","Park");practice=false;Test("");
  Console.WriteLine(checks+" tutorial transitions passed");
 }
}
