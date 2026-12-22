using System.Collections;
using UnityEngine;
using static ThatNight.ChapterTwo.VillageMotorbike;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        // Dress the saved set in play mode. Keep the scene and the rebuild tool independent.
        void FitHeadquarters()
        {
            var room = office.Find("Opharn Co-Manager Office");
            var chief = office.Find("Senior Manager Executive Office");
            var hall = office.Find("Central HQ Corridor");
            if (!room || !chief || !hall) { Debug.LogError("Missing HQ room in opening set"); return; }
            var walnut = room.Find("Credenza body").GetComponent<Renderer>().sharedMaterial;
            var brass = room.Find("West sill").GetComponent<Renderer>().sharedMaterial;
            var dark = hall.Find("Hall lobby mullion C").GetComponent<Renderer>().sharedMaterial;
            var light = hall.Find("Hall LED strip").GetComponent<Renderer>().sharedMaterial;

            void Doorway(Transform parent, string wallName, string doorName, string pullName)
            {
                var wall = parent.Find(wallName);
                var leaf = parent.Find(doorName);
                var handle = parent.Find(pullName);
                if (!wall || !leaf || !handle) return;
                V p = leaf.localPosition;
                float half = leaf.localScale.z * .5f;
                float min = wall.localPosition.z - wall.localScale.z * .5f;
                float max = min + wall.localScale.z;
                // The old continuous sill also carried the solid collider through the opening.
                void Span(Transform piece, float a, float b)
                {
                    piece.localScale = new V(piece.localScale.x, piece.localScale.y, b-a);
                    piece.localPosition = new V(p.x, piece.localPosition.y, (a+b)*.5f);
                }
                Span(Instantiate(wall, parent), min, p.z-half);
                Span(wall, p.z+half, max);
                Box(parent, new V(p.x,2.59f,p.z), new V(.14f,.58f,2*half), walnut);
                Box(parent, new V(p.x,.012f,p.z), new V(.18f,.024f,2*half), brass);
                var hinge = Node(parent, "Open office hinge", new V(p.x,0,p.z-half));
                leaf.SetParent(hinge,true);
                handle.SetParent(hinge,true);
                hinge.localEulerAngles = V.up * (p.x < 0 ? -96f : 96f);
            }
            Doorway(room,"Partition base wall","Manager office door","Door pull");
            Doorway(chief,"Director west base","Director office door","Director door pull");

            // Repeating timber portals carry the entrance canopy rhythm into the hall.
            foreach (float z in new[]{-11.95f,-8.25f,-5.97f,-2.48f,1.34f,3.61f})
            {
                Box(hall,new V(0,3.14f,z),new V(2.94f,.34f,.16f),walnut);
                Box(hall,new V(0,2.96f,z),new V(2.42f,.022f,.1f),light);
                foreach (int s in new[]{-1,1})
                {
                    Box(hall,new V(1.397f*s,1.5f,z),new V(.12f,3,.17f),walnut);
                    Box(hall,new V(1.325f*s,1.1f,z),new V(.026f,.07f,.18f),brass);
                }
            }
            foreach (float x in new[]{-1.24f,1.24f})
                Box(hall,new V(x,.003f,-4.22f),new V(.055f,.006f,15.95f),dark);

            // Shaded colonnade, a raised stone landing and a real step up from the forecourt.
            Box(office,new V(11.47f,-.50f,-19.12f),new V(10.8f,.26f,1.56f),hall.Find("Hall tile floor").GetComponent<Renderer>().sharedMaterial);
            Box(office,new V(11.47f,-.565f,-20.08f),new V(11.1f,.13f,.38f),dark);
            for(int i=0;i<26;i++)
                Box(office,new V(5.97f+i*.49f,3.38f,-17.96f),new V(.092f,.15f,4.17f),walnut);
            foreach(float x in new[]{6.28f,17.32f})
            {
                for(int i=-2;i<=2;i++)
                    Box(office,new V(x+i*.14f,1.46f,-19.43f),new V(.085f,3.74f,.39f),walnut);
                Box(office,new V(x,1.01f,-19.64f),new V(.70f,.052f,.042f),brass);
            }

            // A pool of window light on the listeners, separate from the warm pendants.
            var bounce = Practical(new V(6.92f,2.33f,3.32f),new Color(.72f,.85f,1f),1.15f,4.65f);
            bounce.transform.SetParent(office,true);
            var deskLight = Practical(DeskPoint(.54f,1.42f,.55f),new Color(1f,.68f,.38f),.48f,1.55f);
            deskLight.transform.SetParent(office,true);
        }

        // First-person walk. Round the corners in distance space so turns do not restart the gait.
        IEnumerator CrossOffice(V standing,V startLook)
        {
            float y = standing.y;
            V[] path = { standing, new(-7.14f,y,-3.45f), new(-5.76f,y,-3.55f),
                new(-.10f,y,-3.55f), new(.04f,y,-.54f), new(2.13f,y,-.42f),
                new(4.94f,y,.94f), CupSpot+V.up*y };
            var distances = new float[path.Length];
            for(int i=1;i<path.Length;i++) distances[i]=distances[i-1]+V.Distance(path[i-1],path[i]);
            float length = distances[^1];
            V Along(float d)
            {
                for(int i=1;i<path.Length;i++)
                    if(d<=distances[i]) return V.Lerp(path[i-1],path[i],Mathf.InverseLerp(distances[i-1],distances[i],d));
                return path[^1];
            }
            V Curve(float d) => (Along(d-.58f)+2*Along(d)+Along(d+.58f))*.25f;
            float next = .32f;
            int foot = 0;
            V cup = coffeeMug.position+V.up*.12f;
            yield return Shot("04_CrossOffice",length/1.47f+.72f,t=>{
                float d = length*(t-.048f*Mathf.Sin(t*2*Mathf.PI));
                float gait = Ramp(t,0,.09f)*(1-Ramp(t,.89f,1));
                float phase = (d-.32f)*Mathf.PI/.715f;
                V p = V.Lerp(standing,Curve(d),Ramp(t,0,.08f));
                p = V.Lerp(p,path[^1],Ramp(t,.90f,1));
                V forward = (Curve(d+1.22f)-Curve(d-.18f)).normalized;
                V right = V.Cross(V.up,forward);
                V eye = p + gait*(right*(.017f*Mathf.Cos(phase))+V.up*(.013f*Mathf.Sin(2*phase)));
                V dir = V.Slerp((startLook-standing).normalized,(forward-V.up*.085f).normalized,Ramp(t,0,.12f));
                dir = V.Slerp(dir,(cup-eye).normalized,Ramp(t,.855f,1));
                if(d>=next && t<.975f)
                {
                    var floor = p.x < -1.5f || p.x > 1.5f ? Surface.Wood : Surface.Tile;
                    var clip = shoes[(int)floor,foot++%4];
                    if(!review && clip) steps.PlayOneShot(clip,.49f);
                    next+=.715f;
                }
                Look(eye,eye+dir*Mathf.Lerp(3f,V.Distance(eye,cup),Ramp(t,.85f,1)),21f+3*Ramp(t,.86f,1));
            },null,.57f);
        }
    }
}
