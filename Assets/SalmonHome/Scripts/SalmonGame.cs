using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

namespace SalmonHome
{
    public class SalmonGame : MonoBehaviour
    {
        public enum RunState { Title, Playing, Paused, Exhausted, Won }
        public RunState State { get; private set; } = RunState.Title;
        public SalmonController Salmon { get; private set; }
        public RiverWorld World { get; private set; }
        public RiverAudio Sound { get; private set; }
        public RiverUI UI { get; private set; }
        public float RunTime { get; private set; }
        public int Struggles, Leaps;
        public int Checkpoint { get; private set; }
        public float Progress => Mathf.Clamp01((Salmon.transform.position.x - 3) / (RiverWorld.Goal - 3));
        public string Message { get; private set; }
        public float MessageRemaining { get; private set; }
        public Camera GameCamera { get; private set; }
        Transform focus;
        CinemachineImpulseSource impulse;
        readonly List<Mote> motes = new List<Mote>();
        class Mote { public SpriteRenderer renderer; public Vector2 velocity; public float life, duration, floor; public bool egg; }
        int chapter;
        float finishTime;
        public static SalmonGame Instance { get; private set; }
        void OnEnable() { Instance = this; }
        void Awake()
        {
            Instance = this; Time.timeScale = 1; Application.targetFrameRate = 60; Time.fixedDeltaTime = 1f / 60;
            Physics2D.gravity = new Vector2(0, -18);
            World = new GameObject("TheRiver").AddComponent<RiverWorld>(); World.Build();
            Salmon = new GameObject("SpawningSockeye").AddComponent<SalmonController>(); Salmon.Initialize(this); Salmon.ResetAt(3);
            Sound = gameObject.AddComponent<RiverAudio>(); Sound.Initialize();
            SetupCamera();
            UI = new GameObject("SalmonInterface").AddComponent<RiverUI>(); UI.Initialize(this);
            ShowMessage("Swim home", 3);
        }
        void SetupCamera()
        {
            GameCamera = Camera.main;
            if (!GameCamera) { var o = new GameObject("Main Camera"); o.tag = "MainCamera"; GameCamera = o.AddComponent<Camera>(); }
            GameCamera.orthographic = true; GameCamera.orthographicSize = 5.625f;
            GameCamera.backgroundColor = Palette.Ink; GameCamera.clearFlags = CameraClearFlags.SolidColor;
            GameCamera.allowHDR = GameCamera.allowMSAA = false; QualitySettings.antiAliasing = 0;
            if (!GameCamera.GetComponent<AudioListener>()) GameCamera.gameObject.AddComponent<AudioListener>();
            var pp = GameCamera.GetComponent<PixelPerfectCamera>() ?? GameCamera.gameObject.AddComponent<PixelPerfectCamera>();
            pp.assetsPPU = 32; pp.refResolutionX = 640; pp.refResolutionY = 360;
            pp.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture; pp.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            // Render scanned brushwork at the browser's full resolution.
            pp.enabled = !Resources.Load<Sprite>("PaintedArt/Sky");
            var brain = GameCamera.GetComponent<CinemachineBrain>() ?? GameCamera.gameObject.AddComponent<CinemachineBrain>();
            focus = new GameObject("RiverCameraFocus").transform; focus.position = new Vector3(-.8f, 1.7f, 0);
            var rig = new GameObject("RiverFollowCamera").AddComponent<CinemachineCamera>(); rig.Follow = focus;
            rig.Lens.OrthographicSize = 5.625f;
            var composer = rig.gameObject.AddComponent<CinemachinePositionComposer>(); composer.CameraDistance = 10; composer.Damping = new Vector3(.45f, .6f, 0);
            GameCamera.gameObject.AddComponent<CinemachineImpulseListener>(); impulse = Salmon.gameObject.AddComponent<CinemachineImpulseSource>();
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (MessageRemaining > 0) MessageRemaining -= dt;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.enterKey.wasPressedThisFrame && State == RunState.Title) StartJourney();
                if ((k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame) && (State == RunState.Playing || State == RunState.Paused)) TogglePause();
                if (k.rKey.wasPressedThisFrame && State != RunState.Title) RetryCheckpoint();
                if (k.mKey.wasPressedThisFrame) Sound.ToggleMute();
            }
            if (State == RunState.Playing)
            {
                RunTime += Time.deltaTime;
                float x = Salmon.transform.position.x;
                int c = x >= 100 ? 3 : x >= 68 ? 2 : x >= 36 ? 1 : 0;
                if (c > Checkpoint)
                {
                    Checkpoint = c; chapter = c; Sound.Play("checkpoint"); Splash(Salmon.transform.position, 28);
                    ShowMessage("Checkpoint", 2);
                }
                if (x >= RiverWorld.Goal) CompleteJourney();
                Sound.SetIntensity(!Salmon.InWater ? .2f : Mathf.Clamp01((100 - Salmon.Stamina) / 100));
            }
            else if (State == RunState.Won)
            {
                finishTime += dt;
                if (finishTime < 4 && Random.value < .13f) SpawnEgg();
            }
            AnimateMotes(Time.deltaTime);
            if (focus)
            {
                float x = State == RunState.Title ? -.8f + Mathf.Sin(Time.unscaledTime * .07f) * .8f : Salmon.transform.position.x + 3.8f;
                float y = RiverWorld.Surface(Salmon.transform.position.x) + 1.2f + Mathf.Max(0, Salmon.transform.position.y - RiverWorld.Surface(Salmon.transform.position.x)) * .15f;
                focus.position = Vector3.Lerp(focus.position, new Vector3(x, y, 0), 1 - Mathf.Exp(-dt * 3));
            }
            UI.Refresh();
        }
        void LateUpdate() { if (World && GameCamera) World.Animate(GameCamera); }
        public void StartJourney()
        {
            Time.timeScale = 1; State = RunState.Playing; RunTime = 0; Struggles = Leaps = Checkpoint = chapter = 0; finishTime = 0;
            Salmon.ResetAt(3); Salmon.Body.simulated = true; Sound.Begin(); Sound.Play("click");
            ShowMessage("D / arrows: swim    Space: leap", 5); UI.CloseSettings(); UI.Transition();
        }
        public void TogglePause()
        {
            if (State != RunState.Playing && State != RunState.Paused) return;
            State = State == RunState.Playing ? RunState.Paused : RunState.Playing; Time.timeScale = State == RunState.Paused ? 0 : 1;
            Sound.Duck(State == RunState.Paused); Sound.Play("click"); UI.CloseSettings();
        }
        public void GoTitle()
        {
            State = RunState.Title; Time.timeScale = 1; Salmon.Body.simulated = false; Salmon.ResetAt(3);
            Sound.Duck(false); Sound.Play("click"); UI.CloseSettings(); UI.Transition();
        }
        public void RetryCheckpoint()
        {
            if (State == RunState.Title) return;
            float x = Checkpoint == 0 ? 3 : Checkpoint == 1 ? 36 : Checkpoint == 2 ? 68 : 100;
            Salmon.ResetAt(x); Salmon.Body.simulated = true; State = RunState.Playing; Time.timeScale = 1;
            Sound.Duck(false); UI.CloseSettings(); UI.Transition(); ShowMessage("Try again", 2);
        }
        public void Setback(string message) { Struggles++; RetryCheckpoint(); ShowMessage(message, 5); }
        public void Exhausted() { if (State != RunState.Playing) return; State = RunState.Exhausted; Salmon.Body.simulated = false; Sound.Play("tired"); Sound.Duck(true); UI.Transition(); }
        public void CompleteJourney()
        {
            var position = Salmon.Body.position;
            if (State != RunState.Playing || position.x < RiverWorld.Goal || !Salmon.InWater
                || position.y > RiverWorld.Surface(position.x) - .3f) return;
            State = RunState.Won; Salmon.Body.linearVelocity = Vector2.zero; Salmon.Body.simulated = false;
            Sound.Play("home"); Sound.Duck(false); finishTime = 0; UI.Transition();
            SalmonWebBridge.Complete(RunTime, Leaps, Struggles);
            float best = PlayerPrefs.GetFloat("salmon.best", 0); if (best <= 0 || RunTime < best) PlayerPrefs.SetFloat("salmon.best", RunTime); PlayerPrefs.Save();
        }
        public void ShowMessage(string message, float seconds) { Message = message; MessageRemaining = seconds; }
        public void Impact() { if (impulse) impulse.GenerateImpulseWithVelocity(new Vector3(.09f, .07f, 0)); }
        public void Splash(Vector2 position, int count, bool upward = true)
        {
            for (int i = 0; i < count; i++)
            {
                if (motes.Count >= 100) break;
                var sr = RiverWorld.Draw("WaterDroplet", PixelArt.Get("Pixel"), position + Random.insideUnitCircle * .15f, new Vector2(Random.Range(.5f, 1.4f), Random.Range(.8f, 2f)), 28, i % 3 == 0 ? Palette.Cream : Palette.Mist);
                motes.Add(new Mote { renderer = sr, velocity = new Vector2(Random.Range(-2.2f, 2.2f), upward ? Random.Range(1, 4) : Random.Range(-.3f, .8f)), life = .7f, duration = .7f });
            }
        }
        void SpawnEgg()
        {
            var p = (Vector2)Salmon.transform.position + new Vector2(Random.Range(-1, 1), -.3f);
            var artwork = PaintedArt.Get("Egg"); float size = Random.Range(.19f, .29f);
            var sr = artwork ? PaintedArt.Draw("NextGeneration", artwork, p, Vector2.one * size, 24, Color.white)
                : RiverWorld.Draw("NextGeneration", PixelArt.Get("Pixel"), p, Vector2.one * 1.4f, 24, Palette.Gold);
            motes.Add(new Mote { renderer = sr, velocity = new Vector2(Random.Range(-.2f, .2f), -.25f),
                life = artwork ? 8 : 5, duration = artwork ? 8 : 5, egg = artwork,
                floor = PaintedArt.BedY(p.x) + size / 2 });
        }
        void AnimateMotes(float dt)
        {
            for (int i = motes.Count - 1; i >= 0; i--)
            {
                var m = motes[i]; m.life -= dt;
                if (m.life <= 0) { Destroy(m.renderer.gameObject); motes.RemoveAt(i); continue; }
                m.velocity.y -= dt * (m.egg ? .8f : 4);
                m.renderer.transform.position += (Vector3)(m.velocity * dt);
                if (m.egg && m.renderer.transform.position.y <= m.floor)
                { var p = m.renderer.transform.position; p.y = m.floor; m.renderer.transform.position = p; m.velocity = Vector2.zero; }
                var c = m.renderer.color; c.a = m.egg ? Mathf.Clamp01(m.life / 1.5f) : Mathf.Clamp01(m.life / m.duration); m.renderer.color = c;
            }
        }
        void OnDestroy() { Time.timeScale = 1; if (Instance == this) Instance = null; foreach (var m in motes) if (m.renderer) Destroy(m.renderer.gameObject); }
    }
}
