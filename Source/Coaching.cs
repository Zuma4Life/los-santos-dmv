using System;
using System.Windows.Forms;
public static partial class EntryPoint {
 static bool detailed,speakingLesson;
 static int queuedLesson,lessonAt,voiceUntil,junctionLessonAt,intentAt,coachBanner;
 static void ResetCoach(){
  queuedLesson=lessonAt=voiceUntil=junctionLessonAt=intentAt=coachBanner=0;
  speakingLesson=false;
 }
 static void QueueLesson(int clip,int delay=3800){
  if(!practice||!detailed||clip==0)return;
  queuedLesson=clip;lessonAt=Math.Max(voiceUntil,Now+delay);
 }
 static void CoachTick(){
  if(!practice)return;
  N.DISABLE_CONTROL_ACTION(0,245,true);
  if(Tap(Keys.T)){
   detailed=!detailed;coachBanner=Now+2600;
   queuedLesson=0;
   if(!detailed&&speakingLesson){int save=pendingVoice;StopVoice();pendingVoice=save;}
   if(detailed){
    if(phase==3&&slow==0)QueueLesson(35,0);
    if(phase==4&&turnAt==0)QueueLesson(Rules.LessonFor(deck[paper.Completed]),0);
    junctionLessonAt=0;
   }
  }
  if(!detailed||Now>=correctionUntil)correctionCue=-1;
  if(correctionCue>=0&&player==null&&pendingVoice<0&&Now>=voiceUntil&&Now>=brakeUntil&&Now>=priorityUntil){
   int cue=correctionCue;correctionCue=-1;PlayLine(cue);return;
  }
  if(!detailed||queuedLesson==0||pendingVoice>=0||Now<voiceUntil||Now<lessonAt)return;
  int clip=queuedLesson;queuedLesson=0;
  if(clip==35&&phase==3&&slow==0||clip==36&&phase==3&&approach&&!junction||
    clip>=37&&phase==4&&turnAt==0&&Rules.LessonFor(deck[paper.Completed])==clip)PlayLine(clip);
 }
}
