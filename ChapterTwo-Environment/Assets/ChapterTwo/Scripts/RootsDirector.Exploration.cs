using System.Collections;
using UnityEngine;
using ThatNight.ChapterOne;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool bend,stairs,room;
        V checkpoint=Trailhead;
        float yaw;
        IEnumerator Explore(bool direct)
        {
            SetEvidence();
            SetupTrail();
            ApplyZonePerformance(PerfZone.VillageRoad);
            cam.Restore();cam.SetGrade(.19f,-.10f,1.36f);
            view.nearClipPlane=.035f;
            // Start with flashlight only (full walk/run speed); press G for realistic hand-switch + Harries gun stance
            player.Sidearm=false;
            ResetGunAmmo();
            player.restrictToVillage=false;
            view.fieldOfView=63;
            player.EnableAt(Trailhead,Quaternion.Euler(-5,0,0));
            ResetMapReveal();
            player.LandedHard=impact=>{
                health=Mathf.Max(.1f,health-(impact-7)*.045f);
                scareFlash=.16f;
            };
            playing=true;elapsed=0;
            Fx("NightInsectsForest",.24f);
            if(direct)
            {
                // Seed only this run. A direct launch never reads or writes a save slot.
                RestoreRecord(new Record { letter=true,box=true,diary=true,gateVisited=true,
                    front=1,room=1,energy=1,life=1,torch=true });
                SkipToGiantTree();
            }
            if(pendingLoad!=null){RestoreRecord(pendingLoad);pendingLoad=null;}
            if(review)yield return ReviewClues();
            while(!discovered)
            {
                if(showingLead || prayingAtShrine){yield return null;continue;}
                if(fade>0f)fade=Mathf.MoveTowards(fade,0f,Time.deltaTime*2.1f);
                if(panel!=Panel.None){yield return null;continue;}
                if(diaryUI.IsOpen)
                {
                    if(diaryUI.IsLetter && Time.time>=lineEnd && story.IsPlaying)story.ClearCinematicSubtitle();
                    if(diaryUI.TickInput())
                    {
                        player.SetReading(false);
                        if(!readDiary && diaryUI.HasReadText)
                        {
                            readDiary=true;
                            yield return ForestEcho();
                        }
                    }
                    yield return null;
                    continue;
                }
                V p=view.transform.position;
                UpdateForest(p);
                V local=SiteLayout.HouseLocal(p);
                if(!bend && p.z>-94)
                {
                    bend=true; sound.SetDreadDrone(.085f);
                    checkpoint=RoadPoint(52,-99);yaw=-6;
                }
                if(!visitedGate && metAunt && p.z>-18 && Mathf.Abs(p.x)<25)
                {
                    visitedGate=true;Say("CH2_S07_Protag_01");
                    sound.SetDreadDrone(.135f);
                    checkpoint=RoadPoint(16,-24);yaw=-60;
                }
                if(!stairs && p.z>5 && Mathf.Abs(p.x)<20)
                {
                    stairs=true;checkpoint=new V(0,20.89f,3);yaw=0;
                }
                if(!room && local.z>1 && local.y>3 && local.x<0 && Mathf.Abs(p.x)<20)
                {
                    room=true;sound.SetDreadDrone(.21f);
                    Fx("BedsheetRustle",.32f);
                }
                if(!player.Busy&&!story.IsPlaying&&panel==Panel.None&&inForest)CheckLead(p);
                if(!showingLead && panel==Panel.None){Interact();TickGun(Time.deltaTime);}
                if(!player.Busy && panel==Panel.None && (p.y<1.5f || Input.GetKeyDown(KeyCode.F8)))
                    player.EnableAt(inForest?RoadPoint(p.x,p.z):checkpoint,Quaternion.Euler(0,yaw,0));
                yield return null;
            }
            playing=false;player.DisableControl();steps.Stop();effects.Stop();
            Cursor.visible=false;Cursor.lockState=CursorLockMode.None;
            story.ClearCinematicSubtitle();
        }

        // Echoes Chapter 1's haunting forest cry from behind the house (replaces unrelated 3-knock tap sign)
        IEnumerator ForestEcho()
        {
            player.LockAction(true);
            sound.SilenceAll();
            Fx("NightInsectsForest",.30f);
            ScarePulse("Scream",.22f,.08f);
            yield return new WaitForSeconds(1.15f);
            sound.PlayWeddingEerieWind(.26f);
            sound.SetDreadDrone(.24f);
            player.LockAction(false);
            Say("Clue_Roots");
        }

        IEnumerator ReviewClues()
        {
            V House(float x,float y,float z)=>SiteLayout.HousePoint(new V(x,y,z));
            void Walk(V feet)
            {
                if(player.ReviewWalk(feet))return;
                Debug.LogError($"Blocked {feet} from {view.transform.position}");
                player.EnableAt(feet,Quaternion.identity);
            }
            IEnumerator Record(string name)
            {
                yield return new WaitForEndOfFrame();
                cam.CaptureFrameNow(name,false);
                if(diaryUI.IsOpen)diaryUI.CaptureReview(cam.CaptureOutputDir,name);
                yield return null;
            }
            yield return Record("43_LowerRoad");
            if(recordInserts)BeginInsert("Equipment");
            player.Sidearm=true;
            if(recordInserts)yield return new WaitForSeconds(.82f);
            yield return null;yield return Record("43_Equipment");
            reviewAim=true;yield return new WaitForSeconds(.44f);yield return Record("43_Aim");reviewAim=false;
            if(recordInserts){yield return new WaitForSeconds(.43f);insertActive=false;yield return new WaitForEndOfFrame();}
            for(int i=2;i<=15;i++)
            {
                var point=SiteLayout.HillRoad[i];
                Walk(RoadPoint(point.x,point.y));
                if(i==5)
                {
                    Walk(RoadPoint(51.5f,-92));Walk(RoadPoint(53.9f,-92));
                    player.ReviewLook(ledger.position);
                    if(FindFocus()!=Focus.Save)Debug.LogError("Review could not inspect shelter");
                    yield return Record("43_Shelter");

                    for(int slot=0;slot<5;slot++)
                    {
                        string path=System.IO.Path.Combine(Application.temporaryCachePath,"Opharn-review-"+slot+".json");
                        var data=Snapshot();data.energy=slot*.2f;
                        WriteSlot(path,data);WriteSlot(path,data);
                        if(ReadSlot(path).energy!=data.energy)Debug.LogError("Save mismatch "+slot);
                        System.IO.File.Delete(path);
                    }
                    // Exercise the live offering with an isolated file, never a player slot.
                    string testSave=System.IO.Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid()+".json");
                    Examine(Focus.Save);
                    if(panel!=Panel.Save||prayingAtShrine)Debug.LogError("Expected immediate save page");
                    OpenPanel(Panel.None);
                    if(FindFocus()!=Focus.Save||prayingAtShrine)Debug.LogError("Cancelled offering consumed the shrine");
                    Examine(Focus.Save);
                    SaveAtShrine(0,testSave);
                    if(!prayingAtShrine||panel!=Panel.None)Debug.LogError("Save did not start offering");
                    while(prayingAtShrine&&prayElapsed<1.62f)yield return null;
                    yield return Record("43_PlantThree");
                    while(prayingAtShrine&&prayElapsed<3.75f)yield return null;
                    if(!shrineOffered||threeIncenseModel.parent!=shrinePlantedIncenseRoot||PrayerBow(prayElapsed)<.8f)
                        Debug.LogError("Save mismatch: expected planted incense before sampeah");
                    yield return Record("43_Sampeah");
                    while(prayingAtShrine)yield return null;
                    if(player.Busy||!player.ControlEnabled||FindFocus()==Focus.Save)
                        Debug.LogError("Offering did not release controls or disable the shrine");
                    yield return Record("43_Offering");
                    RestoreRecord(ReadSlot(testSave));
                    System.IO.File.Delete(testSave);
                    player.ReviewLook(ledger.position);
                    if(FindFocus()==Focus.Save||threeIncenseModel.parent!=shrinePlantedIncenseRoot)
                        Debug.LogError("Offering was lost on reload");
                    Walk(RoadPoint(51.5f,-92));
                }
            }
            Walk(RoadPoint(2,-18));
            Walk(RoadPoint(0,-17.5f));
            player.ReviewLook(new V(0,22.4f,-12));
            yield return Record("43_Gate");
            Walk(RoadPoint(0,-14));
            Walk(RoadPoint(-1.15f,-12.35f));
            foreach(var item in new[]{Focus.Entrance,Focus.Case,Focus.Bedroom,Focus.Journal})
            {
                Physics.SyncTransforms();
                switch(item)
                {
                    case Focus.Entrance:
                        Walk(RoadPoint(0,-11.8f));Walk(RoadPoint(0,4));
                        Walk(House(-3.35f,-.11f,-11.96f));Walk(House(-3.35f,-.11f,-10.84f));
                        Walk(House(0,1.19f,-10.84f));Walk(House(0,2.5f,-7.52f));break;
                    case Focus.Case:Walk(House(0,2.5f,-4.7f));Walk(House(-.52f,2.5f,-.93f));break;
                    case Focus.Bedroom:Walk(House(-3.75f,2.5f,-.18f));break;
                    case Focus.Journal:Walk(House(-2.96f,2.5f,4.67f));break;
                }
                player.ReviewLook(Aim(item));
                yield return null;
                focus=FindFocus();
                if(focus!=item)Debug.LogError($"Review could not inspect {item}, found {focus} from {view.transform.position}");
                yield return Record("43_"+item);
                bool isPanel=item==Focus.Entrance||item==Focus.Bedroom;
                var target=isPanel?(item==Focus.Entrance?entranceOpening:bedroomOpening).WorldCenter():Aim(item);
                float distance=isPanel?PanelReach:ApproachDistance(item);
                for(int step=0;step<120;step++)
                    if(player.StepTowardPoint(target,distance,1f/60))break;
                player.ReviewLook(target);
                if(recordInserts)BeginInsert("Reach"+item);
                if(isPanel)
                {
                    var op=item==Focus.Entrance?entranceOpening:bedroomOpening;
                    BeginOpeningDrag(op);
                    for(int frame=0;frame<90&&handTravel<.96f;frame++)yield return null;
                    Push(item,.04f);
                    yield return Record("43_Grip"+item);
                    if(recordInserts)
                        for(int n=0;n<11;n++){Push(item,.057f);yield return null;}
                    else Push(item,.63f);
                    activeOpening=null;ReleaseDoor();player.LockAction(false);
                }
                else if(item==Focus.Case && caseChest!=null)
                {
                    BeginBoxDrag(caseChest);
                    for(int frame=0;frame<90&&handTravel<.90f;frame++)yield return null;
                    caseChest.fraction=1f;caseChest.isOpen=true;caseChest.Apply();SyncBoxFloats();
                    yield return Record("43_Use"+item);
                    activeBox=null;dragging=Focus.None;player.LockAction(false);
                }
                else
                {
                    BeginHandling(item);
                    bool captured=false;
                    while(handling!=Focus.None)
                    {
                        TickHandling();
                        if(!captured&&handTravel>.90f){captured=true;yield return Record("43_Use"+item);}
                        yield return null;
                    }
                    if(diaryUI.IsLetter && diaryUI.IsOpen)
                    {
                        yield return Record("43_LetterText");
                        diaryUI.CloseImmediate();player.SetReading(false);
                    }
                    if(story.IsPlaying){story.ClearCinematicSubtitle();player.LockAction(false);}
                }
                if(recordInserts)
                {
                    yield return new WaitForSeconds(.24f);
                    insertActive=false;
                    yield return new WaitForEndOfFrame();
                }
                yield return null;
            }
            yield return Record("43_Book");
            diaryUI.ShowReadingTextForReview();
            yield return Record("43_DiaryReading");
            diaryUI.CloseImmediate();readDiary=true;player.SetReading(false);
            Walk(House(-2.25f,2.5f,2.25f));Walk(House(-3.75f,2.5f,2.05f));
            Walk(House(-3.75f,2.5f,-.18f));Walk(House(-.52f,2.5f,-.93f));
            Walk(House(0,2.5f,-4.7f));Walk(House(0,2.5f,-7.52f));
            Walk(House(0,1.19f,-10.84f));Walk(House(-3.35f,-.11f,-10.84f));
            Walk(House(-3.35f,-.11f,-11.96f));
            Walk(RoadPoint(-14,6));Walk(RoadPoint(-14,33.5f));
            player.EnableAt(ForestStart,Quaternion.Euler(0,26,0),player.FlashlightOn);
            UpdateForest(ForestStart);
            yield return Record("44_Forest");
            for(int i=1;i<=8;i++)
            {
                V p=i<=4?V.Lerp(ForestStart,Bank,i/4f):V.Lerp(Bank,jewel.position-GroveAxis*1.22f,(i-4)/4f);
                Walk(p);UpdateForest(p);
                if(i==4)
                {
                    player.ReviewLook(worldTree.position+V.up*45f);
                    yield return Record("44_Path");
                }
            }
            story.ClearCinematicSubtitle();player.LockAction(false);
            player.ReviewLook(jewel.position);
            if(FindFocus()!=Focus.Necklace)Debug.LogError("Review could not inspect necklace on foot");
            var late=Snapshot();
            RestoreRecord(late);
            if(!metAunt||!readDiary||!openedCase||entrance<1||bedroom<1)
                Debug.LogError("Save mismatch for investigation");
            player.EnableAt(jewel.position-GroveAxis*1.22f,Quaternion.LookRotation(GroveAxis));
            UpdateForest(view.transform.position);
            player.ReviewLook(jewel.position);
            if(FindFocus()!=Focus.Necklace)Debug.LogError("Review could not inspect necklace");
            story.ClearCinematicSubtitle();player.LockAction(false);
            yield return Record("44_Clearing");Examine(Focus.Necklace);
            if(!discovered)Debug.LogError("Review could not inspect necklace pickup");
        }
    }
}
