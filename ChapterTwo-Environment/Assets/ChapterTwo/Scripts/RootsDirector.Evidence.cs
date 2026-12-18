using UnityEngine;
using ThatNight.ChapterOne;
using S = ThatNight.ChapterOne.SiteLayout;
using V = UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Focus { None, Letter, Entrance, Case, Bedroom, Mirror, Journal, Save, Necklace }
        Focus focus, dragging;
        bool foundLetter, openedCase, readDiary;
        Transform leftDoor, rightDoor, roomDoor, lid, envelope, box;
        float entrance, bedroom, lidAngle, lineEnd;
        V Aim(Focus item) => item switch
        {
            Focus.Save => ledger.position,
            Focus.Necklace => jewel.position,
            Focus.Letter => envelope.position,
            Focus.Entrance => S.HousePoint(new V(0,3.55f,-6.25f)),
            Focus.Bedroom => S.HousePoint(new V(-3.75f,3.52f,1)),
            Focus.Case => box.position+V.up*.08f,
            Focus.Mirror => S.HousePoint(new V(-.42f,3.8f,2.2f)),
            _ => diary.position+V.up*.04f
        };

        void SetEvidence()
        {
            // Older saves of the scene include two generated trails and pre-rotated hinges.
            foreach(string old in new[]{"Muddy footprints to forest","Forest footprints to tree"})
            {
                var trail=yard.Find(old);
                if(trail)Destroy(trail.gameObject);
            }
            foreach(var tr in yard.GetComponentsInChildren<Transform>(true))
            {
                switch(tr.name)
                {
                    case "Wedding fruit procession offering display - Chhoeng Phle Chheu":
                        tr.gameObject.SetActive(false);continue;
                    case "Entrance door left": leftDoor=tr; break;
                    case "Entrance door right": rightDoor=tr; break;
                    case "Bedroom door bridal": roomDoor=tr; break;
                    default:continue;
                }
                tr.localRotation=Quaternion.identity;
                foreach(var col in tr.GetComponentsInChildren<Collider>(true))col.enabled=true;
                if(!tr.GetComponentInChildren<Collider>(true))
                {
                    var panel=tr.gameObject.AddComponent<BoxCollider>();
                    panel.center=new V(.59f,1.12f,0);
                    panel.size=new V(1.17f,2.23f,.073f);
                }
            }
            // Ribbon tied to a tent pole, with a sealed envelope tucked underneath.
            var pole=Node(yard,"Reception post",new V(-1.42f,20.89f,-10.75f));
            Box(pole,V.up*.66f,new V(.067f,1.32f,.067f),velvet);
            Box(pole,V.up*.027f,new V(.36f,.054f,.36f),velvet);
            var stop=pole.gameObject.AddComponent<BoxCollider>();
            stop.size=new V(.14f,1.32f,.14f);stop.center=V.up*.66f;
            envelope=Node(pole,"For my brother",new V(0,1.12f,-.052f));
            envelope.localEulerAngles=new V(-8,15,-7);
            Box(envelope,V.zero,new V(.31f,.174f,.012f),paper);
            Box(envelope,V.back*.008f,new V(.023f,.18f,.005f),velvet);
            Box(envelope,V.back*.009f,new V(.315f,.022f,.005f),velvet);
            Box(envelope,V.back*.014f,V.one*.036f,velvet).localEulerAngles=V.forward*45;
            box=Node(yard,"Bopha's necklace case",S.HousePoint(new V(-.6f,3.19f,.45f)));
            box.rotation=S.HouseRotation*Quaternion.Euler(0,12,0);
            Box(box,V.up*.034f,new V(.346f,.068f,.244f),velvet);
            Box(box,V.up*.07f,new V(.314f,.008f,.209f),paper);
            Box(box,V.up*.075f,new V(.279f,.006f,.181f),velvet);
            lid=Node(box,"Hinge",new V(0,.08f,.12f));
            Box(lid,new V(0,.02f,-.12f),new V(.35f,.04f,.244f),velvet);
            Box(lid,new V(0,-.001f,-.12f),new V(.25f,.004f,.14f),paper);
            Box(lid,new V(0,.012f,-.248f),new V(.052f,.042f,.01f),paper);
            foreach(var lamp in yard.GetComponentsInChildren<Light>(true))
            {
                V p=lamp.transform.position;
                if(Mathf.Abs(p.x)<27 && p.z>-25 && p.z<52)lamp.enabled=false;
            }
            Show(festoons,false);
            Physics.SyncTransforms();
        }

        Focus FindFocus()
        {
            Focus best=Focus.None;
            float score=0;
            for(Focus item=Focus.Letter;item<=Focus.Necklace;item++)
            {
                if(item==Focus.Entrance && !foundLetter || item==Focus.Bedroom && !openedCase)continue;
                if(item==Focus.Entrance && entrance>=1 || item==Focus.Bedroom && bedroom>=1)continue;
                V d=Aim(item)-view.transform.position;
                float range=d.magnitude;
                if(range>2.72f || range<.001f)continue;
                float dot=V.Dot(view.transform.forward,d/range);
                if(dot<.87f || dot<=score)continue;
                if(Physics.Raycast(view.transform.position,d/range,out var hit,range-.17f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    Transform h=hit.transform;
                    if(!(item==Focus.Journal && h.name.Contains("bridal canopy bed") ||
                         item==Focus.Case && h.name.Contains("gift reception") ||
                         item==Focus.Mirror && h.name.Contains("dressing table") ||
                         item==Focus.Entrance && (h.IsChildOf(leftDoor)||h.IsChildOf(rightDoor)) ||
                         item==Focus.Bedroom && h.IsChildOf(roomDoor)))continue;
                }
                best=item;score=dot;
            }
            return best;
        }

        void Say(string id)
        {
            var line=lines[id];
            story.SetCinematicSubtitle(ChapterTwoSpeaker.Protagonist,"Opharn",line.english,id);
            lineEnd=Time.time+Mathf.Max(story.GetVoiceDuration(id)+.24f,story.GetReadableDuration(line.english,id));
        }

        void Push(Focus item,float seconds)
        {
            if(item==Focus.Entrance)
            {
                entrance=Mathf.Min(1,entrance+seconds/.63f);
                leftDoor.localRotation=Quaternion.Euler(0,-94*Ease(entrance),0);
                rightDoor.localRotation=Quaternion.Euler(0,94*Ease(entrance),0);
            }
            if(item==Focus.Bedroom)
            {
                bedroom=Mathf.Min(1,bedroom+seconds/.58f);
                roomDoor.localRotation=Quaternion.Euler(0,-93*Ease(bedroom),0);
            }
        }

        void Examine(Focus item)
        {

            switch(item)
            {
                case Focus.Save: OpenPanel(Panel.Save);break;
                case Focus.Necklace:
                    if(warned)discovered=true;
                    else inspecting=true;
                    break;
                case Focus.Letter:
                    foundLetter=true;Fx("BedsheetRustle",.26f);Say("Clue_Tent");
                    {
                        player.SetReading(true);
                        diaryUI.Letter("បងអូផាន់ សូមមើលក្នុងប្រអប់លើតុទទួលភ្ញៀវក្នុងផ្ទះ។ បុប្ផា",
                            "Brother Opharn, look inside the box on the gift table in the house.\n\nBopha");
                    }
                    break;
                case Focus.Case:
                    openedCase=true;effects.PlayOneShot(doorStop,.25f);Say("Clue_Case");break;
                case Focus.Mirror:
                    Say("Clue_Mirror");break;
                case Focus.Journal:
                    player.SetReading(true);steps.Stop();story.ClearCinematicSubtitle();
                    diaryUI.Open();Fx("BedsheetRustle",.25f);break;
            }
        }

        void Interact()
        {
            if(Time.time>=lineEnd && story.IsPlaying)story.ClearCinematicSubtitle();
            if(openedCase)
            {
                lidAngle=Mathf.MoveTowards(lidAngle,1,Time.deltaTime*3.3f);
                lid.localEulerAngles=V.right*(108*Ease(lidAngle));
            }
            if(handling!=Focus.None){TickHandling();return;}
            focus=FindFocus();
            bool held=Input.GetMouseButton(0);
            if(!held && dragging!=Focus.None)ReleaseDoor();
            if(Cursor.lockState!=CursorLockMode.Locked){if(dragging!=Focus.None)ReleaseDoor();player.LockAction(false);return;}
            if(held && dragging==Focus.None && (focus==Focus.Entrance || focus==Focus.Bedroom))
            {
                dragging=focus;StartDoor();
            }
            if(dragging!=Focus.None)
            {
                if(V.Distance(view.transform.position,Aim(dragging))>2.9f)ReleaseDoor();
                else
                {
                    Push(dragging,Time.deltaTime);
                    if(dragging==Focus.Entrance?entrance>=1:bedroom>=1)ReleaseDoor();
                }
            }
            else if(Input.GetMouseButtonDown(0) && focus!=Focus.None)
            {
                if(focus==Focus.Necklace)Examine(focus);
                else BeginHandling(focus);
            }
            if(dragging!=Focus.None)focus=dragging;
            player.LockAction(dragging!=Focus.None||handling!=Focus.None||interviewing||inspecting||discovered);

        }

        (V point,string kh,string task) Objective()
        {
            if(inForest && warned)return (jewel.position,"យកខ្សែករបស់បុប្ផា","Return to the twin roots and take Bopha’s necklace");
            if(inForest)return (jewel.position,"រកដើមឈើធំ និងខ្សែករបស់បុប្ផា","Explore the forest to find the giant tree and Bopha’s necklace");
            if(readDiary)return (jewel.position,"ចូលព្រៃក្រោយផ្ទះ ទៅរកដើមឈើធំ","Explore the forest behind the house to reach the giant tree");
            if(!foundLetter)return (Aim(Focus.Letter),"រកសំបុត្រនៅសសររោងការ","Find Bopha’s letter on the tent post");
            if(entrance<1)
            {
                var h=S.HouseLocal(view.transform.position);
                V stairs=h.y<1.88f?S.HousePoint(new V(-3.25f,.1f,-10.82f)):
                     h.y<2.57f?S.HousePoint(new V(0,1.28f,-10.82f)):Aim(Focus.Entrance);
                return (stairs,"ឡើងជណ្ដើរឈើ ហើយបើកទ្វារផ្ទះ","Go upstairs to look for the box in Bopha’s house");
            }
            if(!openedCase)return (Aim(Focus.Case),"បើកប្រអប់ក្រហមលើតុទទួលភ្ញៀវ","Open the red necklace case on the gift table");
            if(bedroom<1)return (Aim(Focus.Bedroom),"បើកទ្វារបន្ទប់បុប្ផានៅខាងឆ្វេង","Open Bopha’s bedroom on the left");
            return (Aim(Focus.Journal),"អានសៀវភៅកំណត់ហេតុនៅក្បាលគ្រែ","Read the diary beside Bopha’s pillow");
        }

        void DrawInvestigation(Color gold)
        {
            if(!visiting)DrawVitals();
            if(interviewing||showingLead)return;
            V eye=view.transform.position;
            var (goal,kh,task)=Objective();
            if(eye.z < -30 && !inForest)
            {
                float u=S.ClosestRoadProgress(new Vector2(eye.x,eye.z),out _);
                Vector2 next=S.RoadCenter(u+.075f);
                goal=RoadPoint(next.x,next.y);
                task=eye.z< -98?"Follow the uphill road past the lantern shelter":"Follow the road to the wedding gate";
            }
            KhmerShapedTextRenderer.DrawPlate(new Vector2(Screen.width*.5f,Screen.height*.027f),
                kh,KhmerFontRole.BodyAndSubtitle,16,820,gold,Color.white,1,true);
            Text(task,.076f,16,gold);
            V rel=view.transform.InverseTransformDirection(goal-eye);
            float angle=Mathf.Atan2(rel.x,rel.z)*Mathf.Rad2Deg;
            if(rel.magnitude>1.75f && Mathf.Abs(angle)>19)
                Text(angle<0?"<   LEFT":"RIGHT   >",.11f,13,gold);
            float w=Screen.width,hgt=Screen.height;
            var target=dragging==Focus.None?focus:dragging;
            if(target!=Focus.None)
            {
                var icon=Input.GetMouseButton(0)?grabIcon:openIcon;
                float size=Mathf.Clamp(hgt*.047f,28,58);
                GUI.DrawTexture(new Rect((w-size)/2,(hgt-size)/2,size,size),icon);
            }
            else GUI.DrawTexture(new Rect(w*.5f-1,hgt*.5f-1,2,2),Texture2D.whiteTexture);
            if(elapsed<8 && target==Focus.None && !visiting && !story.IsPlaying)
                Text("SHIFT   Run      F   Light      G   Pistol      RMB   Aim",.79f,15,Color.white);
        }
    }
}
