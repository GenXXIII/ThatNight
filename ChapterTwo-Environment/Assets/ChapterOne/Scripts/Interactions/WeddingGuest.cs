using UnityEngine;
namespace ThatNight.ChapterOne
{
    public sealed class WeddingGuest : WorldInteractable
    {
        public string role;
        [TextArea]public string greeting, weddingAnswer, helpAnswer;
        public Transform head,leftArm,rightArm;
        public bool IsDancingRomvong { get; set; }
        public bool IsRunningSearch { get; set; }
        public override string Prompt=>"Talk to "+displayName+" · "+role;
        public override void Use(PlayerInteraction player)=>player.Talk(this);
        Quaternion headRest;
        Vector3 headPosition;
        void Start(){if(head){headRest=head.localRotation;headPosition=head.localPosition;}}
        void LateUpdate()
        {
            float phase=Time.time+transform.position.x;
            if(head)
            {
                head.localPosition=headPosition+Vector3.up*Mathf.Sin(phase*1.5f)*.006f;
                var camera=Camera.main;
                if(!IsDancingRomvong && !IsRunningSearch && camera && Vector3.Distance(camera.transform.position,transform.position)<4)
                {
                    Vector3 dir=transform.InverseTransformDirection(camera.transform.position-head.position);
                    float yaw=Mathf.Clamp(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,-45,45);
                    head.localRotation=Quaternion.Slerp(head.localRotation,headRest*Quaternion.Euler(0,yaw,0),Time.deltaTime*3);
                }
                else if (IsRunningSearch)
                {
                    float scanYaw = Mathf.Sin(Time.time * 2.8f + transform.position.z * 0.5f) * 28f;
                    head.localRotation = Quaternion.Slerp(head.localRotation, headRest * Quaternion.Euler(0f, scanYaw, 0f), Time.deltaTime * 6f);
                }
                else head.localRotation=Quaternion.Slerp(head.localRotation,headRest,Time.deltaTime*3);
            }
            if (IsDancingRomvong)
            {
                // Graceful traditional Khmer Romvong circle-dance swaying arms
                float d = Time.time * 2.6f + transform.position.x * 0.4f;
                if (leftArm) leftArm.localRotation = Quaternion.Euler(-48f + Mathf.Sin(d) * 16f, Mathf.Cos(d) * 14f, 22f + Mathf.Sin(d * 0.5f) * 10f);
                if (rightArm) rightArm.localRotation = Quaternion.Euler(-52f - Mathf.Sin(d) * 16f, -Mathf.Cos(d) * 14f, -22f - Mathf.Sin(d * 0.5f) * 10f);
            }
            else if (IsRunningSearch)
            {
                // Running into forest holding a flashlight forward with right arm
                float r = Time.time * 9.5f + transform.position.x;
                if (leftArm) leftArm.localRotation = Quaternion.Euler(Mathf.Sin(r) * 32f, 0f, 8f);
                if (rightArm) rightArm.localRotation = Quaternion.Euler(-65f + Mathf.Sin(r * 0.5f) * 8f, Mathf.Sin(Time.time * 2.5f + transform.position.z) * 18f, -6f);
            }
            else
            {
                if(leftArm)leftArm.localRotation=Quaternion.Euler(Mathf.Sin(phase)*2,0,5);
                if(rightArm)rightArm.localRotation=Quaternion.Euler(Mathf.Sin(phase+1)*2,0,-5);
            }
        }
    }
}
