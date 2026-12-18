using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Clean, self-contained First-Person Investigation Controller for THAT NIGHT — Chapter 2.
    /// Zero dependency on Chapter 1's EnvironmentCamera or compound-clamped ForestExploration:
    /// - Smooth WASD movement + Shift brisk walk along the night road, through the police-taped
    ///   wedding entrance, and throughout Chapter 1's Wedding House, Marquee & Forest grounds.
    /// - Crisp 1:1 mouse look with subtle organic walking head-bob.
    /// - Built-in handheld Flashlight spotlight starting ON (toggle with [F] or [L]).
    /// - Reliable grounding onto terrain colliders with SiteLayout.HillHeight fallback.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ChapterTwoFirstPersonController : MonoBehaviour
    {
        public bool useSceneGround;
        public const float EyeHeight = 1.62f;

        public bool ControlEnabled { get; private set; }
        public bool FlashlightOn => flashlight && flashlight.enabled;

        CharacterController body;
        Transform rig;
        Light flashlight;
        float yaw;
        float pitch;
        float verticalVel;
        float bobCycle;
        internal int Footfall { get; private set; }
        internal bool OnWood { get; private set; }
        internal float Pace { get; private set; }
        internal float WalkBobPhase => bobCycle;
        internal Vector2 LookDelta { get; private set; }
        internal bool restrictToVillage;
        float cameraHeight;
        float curBobY;
        float curSwayX;
        float curRoll;
        float landDip;
        float breathClock;
        Vector3 smoothedMove;

        internal float Stamina=1;
        internal bool Sidearm;
        internal bool Aiming=>ControlEnabled&&!Busy&&!useSceneGround&&Sidearm&&Input.GetMouseButton(1)&&Cursor.lockState==CursorLockMode.Locked;
        internal bool Busy { get; private set; }
        bool winded;
        internal void RestoreEnergy(float value)
        {
            Stamina=Mathf.Clamp01(value);
            winded=Stamina<=0;
        }
        internal System.Action<float> LandedHard;
        float facing, elevation;
        internal void LockAction(bool active)
        {
            if(active==Busy)return;
            Busy=active;
            facing=yaw;elevation=pitch;
            smoothedMove=Vector3.zero;
            Pace=0;
        }

        void Awake()
        {
            EnsureFlashlight();
            if (flashlight) flashlight.enabled = false;
        }

        void EnsureFlashlight()
        {
            if (flashlight) return;
            var existing = transform.Find("Ch2_PlayerFlashlight");
            if (existing) flashlight = existing.GetComponent<Light>();
            if (!flashlight)
            {
                var go = new GameObject("Ch2_PlayerFlashlight");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(-0.17f, -0.12f, 0.5f);
                go.transform.localRotation = Quaternion.Euler(1f, 1.5f, 0f);
                flashlight = go.AddComponent<Light>();
                flashlight.type = LightType.Spot;
                flashlight.color = new Color(1.0f, 0.95f, 0.84f);
                flashlight.intensity = 1.72f;
                flashlight.range = 48f;
                flashlight.spotAngle = 69f;
                flashlight.innerSpotAngle = 17f;
                flashlight.shadows = LightShadows.Soft;
                flashlight.shadowStrength = 0.72f;
            }
        }

        internal void AlignBeam(Vector3 position)
        {
            if(!flashlight||!flashlight.enabled)return;
            flashlight.transform.localPosition=position;
            flashlight.transform.localRotation=Quaternion.LookRotation(Vector3.forward*6-position);
        }

        public void SetFlashlight(bool on)
        {
            EnsureFlashlight();
            if (flashlight) flashlight.enabled = on;
        }

        public void EnableAt(Vector3 feetWorldPos, Quaternion lookRotation, bool flashlightStartsOn = true)
        {
            EnsureFlashlight();
            if (!rig)
            {
                var rigGo = new GameObject("Ch2_PlayerWalkingRig");
                // A downward look can intersect the player's own shoulder before the clue.
                rigGo.layer=LayerMask.NameToLayer("Ignore Raycast");
                rig = rigGo.transform;
                body = rigGo.AddComponent<CharacterController>();
                body.height = 1.70f;
                body.radius = 0.28f;
                body.center = new Vector3(0f, 0.85f, 0f);
                body.stepOffset = 0.35f;
                body.slopeLimit = 48f;
                body.skinWidth = 0.035f;
            }

            LockAction(false);
            if(body)body.enabled=false;
            // Only snap to nearby floors, never the roof above a room.
            float groundY = useSceneGround || restrictToVillage ? feetWorldPos.y : SiteLayout.HillHeight(feetWorldPos.x, feetWorldPos.z);
            if (Physics.Raycast(new Vector3(feetWorldPos.x, groundY + 0.63f, feetWorldPos.z), Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore))
                groundY = hit.point.y;


            rig.position = new Vector3(feetWorldPos.x, groundY + 0.04f, feetWorldPos.z);
            if (body) body.enabled = true;

            Vector3 euler = lookRotation.eulerAngles;
            yaw = euler.y;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -75f, 75f);
            rig.rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.position = rig.position + Vector3.up * EyeHeight;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            verticalVel = -2f;
            smoothedMove = Vector3.zero;
            bobCycle=0;cameraHeight=rig.position.y;Pace=0;
            curBobY = 0f;
            curSwayX = 0f;
            curRoll = 0f;
            landDip = 0f;
            LookDelta = Vector2.zero;
            ControlEnabled = true;

            SetFlashlight(flashlightStartsOn);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        internal void SetReading(bool reading)
        {
            ControlEnabled = !reading;
            smoothedMove = Vector3.zero;
            Cursor.lockState = reading ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = reading;
        }

        public void DisableControl()
        {
            if(body)body.enabled=false;
            ControlEnabled = false;
            SetFlashlight(false);
        }

        void Update()
        {
            if (!ControlEnabled || !rig || !body) return;

            if(Busy)
            {
                if(Cursor.lockState==CursorLockMode.Locked)
                {
                    yaw=Mathf.Clamp(yaw+Input.GetAxisRaw("Mouse X")*1.1f,facing-9,facing+9);
                    pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.1f,elevation-6,elevation+6);
                    transform.rotation=Quaternion.Euler(pitch,yaw,0);
                }
                return;
            }
            if(!useSceneGround && Cursor.lockState==CursorLockMode.Locked)
            {
                if(Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.L))SetFlashlight(!FlashlightOn);
                if(Input.GetKeyDown(KeyCode.G))Sidearm=!Sidearm;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float mx = Input.GetAxisRaw("Mouse X") * 2.25f;
                float my = Input.GetAxisRaw("Mouse Y") * 2.25f;
                yaw += mx;
                pitch = Mathf.Clamp(pitch - my, -78f, 78f);
                LookDelta = Vector2.Lerp(LookDelta, new Vector2(mx, my), 1f - Mathf.Exp(-16f * Time.deltaTime));
            }
            else
            {
                LookDelta = Vector2.Lerp(LookDelta, Vector2.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }

            if(Cursor.lockState!=CursorLockMode.Locked)return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            rig.rotation = Quaternion.Euler(0f, yaw, 0f);

            Vector3 input = new(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            Vector3 desired = rig.TransformDirection(Vector3.ClampMagnitude(input, 1f));
            Move(desired,dt,Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        }

        // The standalone chapter review walks the same capsule and world colliders at 60 Hz.
        internal bool ReviewWalk(Vector3 destination)
        {
            for(int i=0;i<1500;i++)
            {
                Vector3 offset=destination-rig.position;offset.y=0;
                if(offset.sqrMagnitude<.0144f)
                {
                    smoothedMove=Vector3.zero;
                    return Mathf.Abs(destination.y-rig.position.y)<.45f;
                }
                yaw=Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;
                rig.rotation=Quaternion.Euler(0,yaw,0);
                Move(offset.normalized,1f/60,false);
            }
            return false;
        }

        internal void SyncView()=>ReviewLook(transform.position+transform.forward);
        internal void ReviewLook(Vector3 point)
        {
            Vector3 look=Quaternion.LookRotation(point-transform.position).eulerAngles;
            yaw=look.y;pitch=Mathf.DeltaAngle(0,look.x);
            transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }

        void Move(Vector3 desired,float dt,bool sprint)
        {
            // Weighty natural human acceleration and crisp grounded stop
            float smooth = 1f - Mathf.Exp(-(desired.sqrMagnitude > 0.001f ? 9.5f : 13.5f) * dt);
            smoothedMove = Vector3.Lerp(smoothedMove, desired, smooth);
            if (smoothedMove.sqrMagnitude < 0.0001f) smoothedMove = Vector3.zero;

            if (body.isGrounded && verticalVel < 0f) verticalVel = -2f;
            verticalVel = Mathf.Max(-28f, verticalVel - 22f * dt);

            var before=rig.position;
            var local=SiteLayout.HouseLocal(before);
            OnWood=local.y>.06f && local.z>-11.8f && local.z<6.4f && Mathf.Abs(local.x)<7.7f;
            if(Stamina>=.999f)winded=false;
            sprint &= !Aiming && !useSceneGround && !winded && desired.sqrMagnitude>.01f;
            Stamina=Mathf.Clamp01(Stamina+dt*(sprint?-.16f:.24f));
            if(Stamina<=0)winded=true;
            float speed = useSceneGround ? 1.25f : OnWood ? (sprint?2.85f:1.75f) : (sprint?6.2f:2.65f);
            if(Aiming)speed*=.68f;
            // Free exploration: only keep the player from walking off the far southern road cliff or outer map borders
            if(!useSceneGround)
            {
                Vector3 next=before+smoothedMove*(speed*dt);
                if(next.z < -166f && smoothedMove.z < 0f) smoothedMove.z = 0f;
                if(next.x > 64f && smoothedMove.x > 0f) smoothedMove.x = 0f;
                if(next.x < -1430f && smoothedMove.x < 0f) smoothedMove.x = 0f;
                if(next.z > 1545f && smoothedMove.z > 0f) smoothedMove.z = 0f;
            }
            bool hadSupport=body.isGrounded;
            body.Move((smoothedMove * speed + Vector3.up * verticalVel) * dt);
            if(!hadSupport&&body.isGrounded&&verticalVel < -4.2f)
            {
                landDip = Mathf.Clamp(landDip - Mathf.Abs(verticalVel) * 0.012f, -0.09f, 0f);
                if(verticalVel < -7f) LandedHard?.Invoke(-verticalVel);
            }
            if(hadSupport&&!body.isGrounded&&OnWood&&local.z < -7.8f && verticalVel<0)
                body.Move(Vector3.down*.19f);

            // Prevent falling below mathematical terrain surface anywhere along the village road/grounds/forest
            float minGround = useSceneGround ? 0f : SiteLayout.HillHeight(rig.position.x, rig.position.z);
            if (rig.position.y < minGround - 0.15f)
            {
                body.enabled = false;
                rig.position = new Vector3(rig.position.x, minGround + 0.04f, rig.position.z);
                body.enabled = true;
                verticalVel = -1f;
            }

            // Realistic human weight transfer, figure-8 gait head-bob, subtle breathing, and strafe roll
            Vector3 moved=rig.position-before;
            moved.y=0;
            Pace=moved.magnitude/Mathf.Max(dt,.001f);
            breathClock += dt;
            float mag=Mathf.Clamp01(Pace/1.85f);
            float sprintBoost=Mathf.InverseLerp(2.4f,5.8f,Pace);
            float stride=Mathf.Lerp(.78f,1.48f,Mathf.InverseLerp(1.6f,5.6f,Pace));
            if(OnWood && local.z < -8f)stride=.50f;
            float prior=bobCycle;
            if((body.isGrounded && hadSupport) || Mathf.Abs(rig.position.y-minGround)<.1f)
                bobCycle+=Mathf.Min(.95f,moved.magnitude/stride)*Mathf.PI;
            if(Mathf.FloorToInt(prior/Mathf.PI)!=Mathf.FloorToInt(bobCycle/Mathf.PI))Footfall++;
            float damp=1-Mathf.Exp(-12f*dt);
            float bobAmpY=Mathf.Lerp(.020f,.038f,sprintBoost)*(Aiming?.35f:1f);
            float bobAmpX=Mathf.Lerp(.015f,.024f,sprintBoost)*(Aiming?.35f:1f);
            float idleBreath=Mathf.Sin(breathClock*1.55f)*(Aiming?.0014f:.0042f)*(1f-mag*0.7f);
            float targetBobY=-Mathf.Cos(bobCycle*2f)*bobAmpY*mag+idleBreath;
            float targetSwayX=Mathf.Sin(bobCycle)*bobAmpX*mag;
            float strafeDot=Vector3.Dot(smoothedMove,rig.right);
            float targetRoll=-curSwayX*18f-strafeDot*(Aiming?0.4f:1.35f);
            curBobY=Mathf.Lerp(curBobY,targetBobY,damp);
            curSwayX=Mathf.Lerp(curSwayX,targetSwayX,damp);
            curRoll=Mathf.Lerp(curRoll,targetRoll,1f-Mathf.Exp(-9f*dt));
            landDip=Mathf.Lerp(landDip,0f,1f-Mathf.Exp(-11f*dt));
            cameraHeight=rig.position.y+Mathf.Clamp((cameraHeight-rig.position.y)*(1-damp),-.19f,.19f);
            transform.position=rig.position+Vector3.up*(EyeHeight+curBobY+landDip+cameraHeight-rig.position.y)+rig.right*curSwayX;
            transform.rotation = Quaternion.Euler(pitch + landDip * 18f, yaw, curRoll);
        }

        void OnDestroy()
        {
            if (rig) Destroy(rig.gameObject);
        }
    }
}
