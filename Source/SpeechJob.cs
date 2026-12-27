using System;
using System.Threading;

// One Windows output stream at a time, including after interrupting an instruction.
// The worker owns all device I/O and never touches RAGE or the game world.
internal sealed class SpeechJob : IDisposable {
 static readonly object output=new object();
 readonly object channel;
 readonly string file;
 volatile bool cancelled,finished,suspended;
 volatile float pan,gain,rear;
 public string Error {get;private set;}
 public volatile bool Talking;
 public bool Active {get{return !finished;}}
 public SpeechJob(string path,float side,float level,object lane=null,float behind=0){
  rear=behind;
  channel=lane??output;
  file=path;pan=side;gain=level;
  if(!ThreadPool.QueueUserWorkItem(Run))throw new InvalidOperationException("Audio worker unavailable");
 }
 public void Update(float side,float level,float behind=0){rear=behind;pan=side;gain=level;suspended=false;}
 public void Pause(){suspended=true;}
 void Run(object unused){
  try{
   lock(channel){
    if(cancelled)return;
    using(var stream=new SpatialSpeech(file)){
     while(!cancelled){
      if(!suspended&&!stream.Pump(pan,gain,rear))break;
      Talking=!suspended&&stream.Voiced;
      Thread.Sleep(10);
     }
    }
   }
  }catch(Exception e){Error=e.Message;}
  finally{Talking=false;finished=true;}
 }
 public void Dispose(){cancelled=true;}
}
