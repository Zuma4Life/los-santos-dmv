using Rage;
public static partial class EntryPoint {
 static readonly TurnReturn cancelSignal=new TurnReturn();
 static void ReturnStalk(){
  if(hazards||signal==0||gear!=1)return;
  if(cancelSignal.Update(Now,signal,car.Heading,speed,steering)){
   Lights(0);Foley("RelayOff");
  }
 }
}
