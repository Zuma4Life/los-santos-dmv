using System;
public static partial class EntryPoint {
 // Keep the canonical cue for speech and repeated orders. Match each subtitle to the chosen recording.
 static readonly string[] alternate={
  "Welcome aboard. Please get in the driver's seat.",
  "Set up the car, then pull away when ready.",
  "Set your driving position, adjust your mirrors and buckle up.",
  "Pull away when it's clear.",
  "Check the mirrors and indicate before you pull away.",
  "When safe, take the next left.",
  "Take the next right if it is safe.",
  "Move one lane left when you have a safe gap.",
  "Move one lane right when you have a safe gap.",
  "Keep straight for the next eighty metres.",
  "Pull in on the right where it's safe to stop.",
  "Brake now! Emergency stop.",
  "Parallel park in reverse between the four markers.",
  "Back into the marked bay on the right.",
  "Pull forward into the angled space on your right.",
  "Come to a stop on the incline and keep the brake applied.",
  "When the road is clear, make a three-point turn.",
  "Come to a full stop before the white line. Then continue.",
  "Watch the practice lights. Wait for green before crossing.",
  "Keep the car inside the solid lines.",
  "Leave the roundabout at the second exit.",
  "Park on the right and secure the vehicle.",
  "Check for traffic. Pull away when clear.",
  "Good. Keep driving safely.",
  "That's fine. Continue until it's safe.",
  "Keep an eye on your speed.",
  "Look over your shoulder.",
  "Check the mirrors again.",
  "Indicate before you move.",
  "There's no rush.",
  "Find a safe place to stop for your review.",
  "Give me a moment to check your results.",
  "Let's go over your drive.",
  "You've passed. Congratulations!",
  "You haven't passed on this attempt."
 };
 static readonly Random voiceRandom=new Random();
 static readonly int[,] takes=new int[2,57];
 static int PickTake(int cue){
  int actor=female?1:0,prior=takes[actor,cue];
  int choice=prior==0?voiceRandom.Next(2)+1:3-prior;
  takes[actor,cue]=choice;
  return choice-1;
 }
 static int correctionUntil,correctionRank,correctionCue=-1;
 static string correctionTitle="",correctionAdvice="";
 static int AdviceClip(string s){
  if(s.Contains("closely"))return 40;
  if(s.Contains("rolling stop")||s.Contains("stop sign"))return 41;
  if(s.Contains("red signal"))return 42;
  if(s.Contains("gap")||s.Contains("merge")||s.Contains("cut in"))return 43;
  if(s.Contains("unsafe turn"))return 44;
  if(s.Contains("junction obstructed"))return 45;
  if(s.Contains("turn-only"))return 46;
  if(s.Contains("wrong way"))return 47;
  if(s.Contains("behind reversing"))return 26;
  if(s.Contains("pedestrian"))return 48;
  if(s.Contains("imminent collision"))return 49;
  if(s.Contains("harsh braking"))return 50;
  if(s.Contains("mirror"))return 51;
  if(s.Contains("shoulder"))return 52;
  if(s.Contains("signal"))return 53;
  if(s.Contains("missed instruction")||s=="wrong turn")return 54;
  if(s.Contains("hill rollback"))return 55;
  if(s.Contains("speed")||s.Contains("fast"))return 25;
  if(s.Contains("cone")||s.Contains("curb"))return 29;
  return -1;
 }
}
