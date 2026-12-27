using System;
public static class SafetyRules {
 public static bool Pedestrian(float x,float y,float dz,float lateral,float longitudinal,float own){
  if(Math.Abs(dz)>1.8f||y<2||y>32||own<.75f||own-longitudinal<.5f)return false;
  float t=(y-2)/(own-longitudinal);
  return t<3.2f&&Math.Abs(x)<7&&Math.Abs(x+lateral*t)<1.75f;
 }
 public static bool Gap(float distance,float own,float ahead){
  if(own<.7f||distance<=0||ahead< -1)return false;
  return distance<4.5f+Math.Max(1.8f,own*(own<6?1.15f:1.6f));
 }
 public static bool Siren(float side,float ahead,float height,float alignment,float closing){
  return Math.Abs(side)<2.2f&&ahead< -4&&ahead> -60&&Math.Abs(height)<2.5f&&alignment>.85f&&(closing>1.5f||ahead> -17);
 }
 public static bool Blocked(bool queued,bool enteredQueued,bool stopped,bool atSignal,int ms){
  return queued&&enteredQueued&&stopped&&!atSignal&&ms>=5500;
 }
 public static bool CutIn(float ahead,float side,float own,float other){
  return ahead<0&&Math.Abs(side)<2.1f&&-ahead<4.5f+Math.Max(5,other*1.15f)&&own>3;
 }
 public static bool CircleInner(float radius,float forward,float side){
  return forward>25&&forward<34&&side< -5&&radius>5.8f&&radius<8.15f;
 }
 public static string Explain(string reason){
  string s=reason.ToLowerInvariant();
  if(s.Contains("hill rollback"))return "Hold the brake until the car is ready to pull uphill. Release smoothly as you move off.";
  if(s.Contains("late emergency"))return "React as soon as the emergency stop is called. Brake firmly and keep the car straight.";
  if(s.Contains("mirror")&&s.Contains("shoulder"))return "Check the mirrors, signal, then look over your shoulder before moving across.";
  if(s.Contains("prohibited"))return "Check the restriction before turning. Continue to the next permitted turn instead.";
  if(s.Contains("no passing"))return "Stay behind the vehicle until the passing restriction ends and the road is clear.";
  if(s.Contains("wrong turn signal"))return "Check the arrow on the dash. Signal toward the intended turn before steering.";
  if(s.Contains("late turn signal"))return "Let your indicator flash for at least 1.2 seconds before steering.";
  if(s.Contains("red signal"))return "Stop before the white line. Wait for green and check the intersection before moving.";
  if(s.Contains("vehicle damage"))return "Check clearance on both sides. Slow down before passing a tight spot.";
  if(s.Contains("behind reversing"))return "Look through the rear window and check both sides. Wait until the person has moved away.";
  if(s.Contains("pedestrian"))return "Ease off before the crossing. Stop short and wait for the pedestrian to clear your path.";
  if(s.Contains("siren")||s.Contains("emergency vehicle"))return "Check both mirrors and make space without entering the junction or blocking a crossing.";
  if(s.Contains("roundabout")||s.Contains("second exit")||s.Contains("at exit"))return "Use the outside lane for this drill. Pass the first exit, then signal right before leaving.";
  if(s.Contains("junction obstructed"))return "Wait before the intersection until there is room for the whole car on the far side.";
  if(s.Contains("overtak")||s.Contains("cut in"))return "Check your mirrors before passing. Return only when there is a clear gap behind you.";
  if(s.Contains("closely")||s.Contains("collision")||s.Contains("impact"))return "Look past the car ahead. Ease off earlier and leave room to stop if the queue brakes.";
  if(s.Contains("merge")||s.Contains("gap"))return "Check closing traffic in the target lane. Wait for space ahead and behind before moving.";
  if(s.Contains("turn-only")||s.Contains("wrong turn")||s.Contains("wrong direction"))return "Read the lane arrows on approach. Follow your lane if it is too late to change safely.";
  if(s.Contains("blind")||s.Contains("shoulder"))return "Look past the side window on the side you intend to move toward. Check again if delayed.";
  if(s.Contains("mirror"))return "Look at the centre and relevant side mirror before you signal or change position.";
  if(s.Contains("red signal")||s.Contains("stop"))return "Brake early and stop the front bumper before the line. Wait until the way is clear.";
  if(s.Contains("signal"))return "Indicate toward your intended path early enough to give other drivers time to react.";
  if(s.Contains("speed")||s.Contains("fast")||s.Contains("brak"))return "Ease off sooner. Check speed before the bend or sign and brake progressively.";
  if(s.Contains("wrong way")||s.Contains("no-entry"))return "Check the direction signs and traffic flow before entering a new road.";
  if(s.Contains("turn")||s.Contains("yield"))return "Wait for crossing traffic to clear, then turn smoothly into the correct lane.";
  if(s.Contains("lane")||s.Contains("boundary"))return "Hold a steady line between the markings. Change lanes only across a permitted boundary.";
  if(s.Contains("bay")||s.Contains("curb")||s.Contains("cone"))return "Approach at walking pace. Use both mirrors to check clearance and straighten the wheels.";
  return "Review your speed and position at the marked instant. Pause and reassess before trying again.";
 }
}
