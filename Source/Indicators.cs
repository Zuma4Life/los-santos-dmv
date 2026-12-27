public static class Indicators {
 public static int Input(bool left,bool right,bool cancel){
  return cancel || (left&&right) ? 2 : left ? 1 : right ? -1 : 0;
 }
 public static int Toggle(int active,int press){
  if(press==0)return active;
  return press==2||press==active ? 0 : press;
 }
 public static string Fault(int active,int required,int elapsed){
  if(active==0)return "No turn signal";
  if(active!=required)return "Wrong turn signal";
  return elapsed<1200?"Late turn signal":null;
 }
 public static string Display(int active,int elapsed){
  if(active==0)return "~c~[ Left  ] Right";
  return (elapsed%800<400?"~g~":"~c~")+(active==1?"< LEFT":"RIGHT >");
 }
}
