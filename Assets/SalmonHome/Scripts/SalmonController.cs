using UnityEngine;
using UnityEngine.InputSystem;

namespace SalmonHome
{
    public class SalmonController : MonoBehaviour
    {
        public float SwimSpeed = 5.4f;
        public float LeapSpeed = 11.5f;
        public float Stamina { get; private set; } = 100;
        public bool InWater { get; private set; }
        public bool Resting { get; private set; }
        public bool LeftHeld { get; set; }
        public bool RightHeld { get; set; }
        public bool LeapHeld { get; set; }
        public Rigidbody2D Body { get; private set; }
        public SpriteRenderer Visual { get; private set; }
        SalmonGame game;
        PaintedSalmon painted;
        float leapCooldown, grace, bumpCooldown, splashCooldown, swimTick, airTime;
        bool wasWet, jumpQueued;
        int facing = 1;
        public void Initialize(SalmonGame owner)
        {
            game = owner;
            Body = gameObject.AddComponent<Rigidbody2D>(); Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate; Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = gameObject.AddComponent<CapsuleCollider2D>(); collider.direction = CapsuleDirection2D.Horizontal; collider.size = new Vector2(1.55f, .5f);
            collider.sharedMaterial = new PhysicsMaterial2D("SalmonSmooth") { friction = 0, bounciness = 0 };
            var artwork = Resources.Load<Sprite>("PaintedArt/Salmon");
            Visual = RiverWorld.Draw("SockeyeSalmon", artwork ? artwork : PixelArt.Get("Fish0"), transform.position, Vector2.one * .82f, 20, parent: transform);
            if (artwork) { painted = Visual.gameObject.AddComponent<PaintedSalmon>(); painted.Initialize(Visual); }
            Body.simulated = false;
        }
        public void ResetAt(float x)
        {
            transform.position = new Vector3(x, RiverWorld.Surface(x) - .42f, 0); Body.position = transform.position; Body.linearVelocity = Vector2.zero;
            Stamina = 100; leapCooldown = grace = bumpCooldown = airTime = 0; facing = 1;
            InWater = wasWet = true; Resting = RiverWorld.InRest(x);
            LeftHeld = RightHeld = LeapHeld = jumpQueued = false; Visual.color = painted ? Color.white : Palette.Light(Palette.Cream, 1);
            Visual.transform.localPosition = Vector3.zero; Visual.transform.localRotation = Quaternion.identity;
        }
        void Update()
        {
            if (!game || !Visual) return;
            if (game.State == SalmonGame.RunState.Playing)
            {
                var k = Keyboard.current;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) jumpQueued = true;
            }
            float speed = Body.linearVelocity.magnitude;
            int frame = Mathf.FloorToInt(Time.unscaledTime * (game.State == SalmonGame.RunState.Playing ? 5 + speed * 2 : 5)) % 4;
            if (!painted) Visual.sprite = PixelArt.Get("Fish" + frame);
            Visual.flipX = facing < 0;
            float angle = Mathf.Clamp(Body.linearVelocity.y * 3.2f, -28, 35) * facing;
            Visual.transform.localRotation = Quaternion.Lerp(Visual.transform.localRotation, Quaternion.Euler(0, 0, angle), Time.unscaledDeltaTime * 12);
            Visual.transform.localPosition = game.State == SalmonGame.RunState.Title ? new Vector3(0, Mathf.Sin(Time.unscaledTime * 2) * .07f) : Vector3.zero;
            Visual.color = game.State == SalmonGame.RunState.Playing && bumpCooldown > .5f && (int)(Time.unscaledTime * 15) % 2 == 0 ? Palette.Coral : painted ? Color.white : Palette.Light(Palette.Cream, 1);
            if (painted) painted.Animate(speed, game.State == SalmonGame.RunState.Paused);
        }
        void FixedUpdate()
        {
            if (!game || game.State != SalmonGame.RunState.Playing) return;
            float dt = Time.fixedDeltaTime;
            leapCooldown -= dt; grace -= dt; bumpCooldown -= dt; splashCooldown -= dt;
            var k = Keyboard.current;
            bool left = LeftHeld || (k != null && (k.aKey.isPressed || k.leftArrowKey.isPressed));
            bool right = RightHeld || (k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed));
            bool leap = jumpQueued || LeapHeld || (left && right);
            float direction = (right ? 1 : 0) - (left ? 1 : 0);
            if (direction != 0) facing = direction > 0 ? 1 : -1;
            float surface = RiverWorld.Surface(Body.position.x);
            InWater = Body.position.y < surface - .08f && grace <= 0;
            Resting = InWater && RiverWorld.InRest(Body.position.x) && direction == 0 && !leap;
            float current = RiverWorld.CurrentStrength(Body.position.x, Time.fixedTime);
            var v = Body.linearVelocity;
            if (InWater)
            {
                Body.gravityScale = 0;
                float targetY = (surface - .48f - Body.position.y) * 6;
                v.y = Mathf.Lerp(v.y, Mathf.Clamp(targetY, -3, 5), dt * 7);
                v.x = Mathf.MoveTowards(v.x, direction * SwimSpeed - current, dt * 15);
                if (direction == 0 && RiverWorld.InRest(Body.position.x)) v.x = Mathf.MoveTowards(v.x, 0, dt * 7);
                Stamina = Mathf.Clamp(Stamina + (Resting ? 22 : direction == 0 ? 6 : -2.0f) * dt, 0, 100);
                if (!wasWet && splashCooldown <= 0) { game.Splash(Body.position, 18); splashCooldown = .35f; game.Sound.Play("splash"); }
                if (leap && leapCooldown <= 0 && Stamina >= 8)
                {
                    v = new Vector2(facing * (SwimSpeed + 2), LeapSpeed); grace = .19f; leapCooldown = .85f;
                    Stamina -= 8; InWater = false; game.Leaps++; game.Splash(Body.position, 22); game.Sound.Play("leap");
                }
                swimTick += dt;
                if (direction != 0 && swimTick > .43f) { swimTick = 0; game.Splash(Body.position - Vector2.right * facing * .6f, 2, false); game.Sound.Play("stroke", .2f); }
                airTime = 0;
            }
            else
            {
                Body.gravityScale = 1;
                if (direction != 0) v.x = direction * (SwimSpeed + 2);
                Stamina = Mathf.Max(0, Stamina - dt * .3f); airTime += dt;
                if (airTime > 3.5f) { game.Setback("Back to the water"); return; }
            }
            Body.linearVelocity = v; wasWet = InWater; jumpQueued = false;
            if (Stamina <= 0) game.Exhausted();
            if (Body.position.y < surface - 8 || Body.position.x < -2) game.Setback("Swept downstream");
            if (Vector2.Distance(Body.position, game.World.BirdPosition) < .85f && bumpCooldown <= 0) Hit("Watch the eagle");
        }
        void OnCollisionEnter2D(Collision2D collision)
        {
            if (game && game.State == SalmonGame.RunState.Playing && collision.gameObject.name != "RiverBoundary" && bumpCooldown <= 0 && collision.relativeVelocity.magnitude > 2.7f)
                Hit("Time your leap");
        }
        void Hit(string message)
        {
            bumpCooldown = 1.3f; Stamina = Mathf.Max(1, Stamina - 7); game.Struggles++;
            Body.linearVelocity = new Vector2(-2, 1.5f); game.Sound.Play("bump"); game.Splash(Body.position, 10); game.Impact(); game.ShowMessage(message, 3);
        }
    }
}
