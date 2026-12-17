using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SalmonHome
{
    public class RiverUI : MonoBehaviour
    {
        static readonly Color Teal=Palette.Hex("20A697"),Orange=Palette.Hex("FF4D00"),Grey=Palette.Hex("D9D9D9");
        const float Width=1374,Height=773,PanelOpacity=.8f;
        SalmonGame game;RectTransform root;
        TMP_FontAsset regular,semibold;
        GameObject title,hud,pause,ended,settings;
        UnityEngine.UI.Image energy,progress,fade,hintBacking,soundOn;
        TextMeshProUGUI hint;
        GameObject winContent,loseContent;
        float fading;bool settingsOpen;

        public void Initialize(SalmonGame owner)
        {
            game=owner;regular=Resources.Load<TMP_FontAsset>("UserUI/Fonts/InterTightRegular");semibold=Resources.Load<TMP_FontAsset>("UserUI/Fonts/InterTightSemiBold");
            var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(Width,Height);scale.matchWidthOrHeight=.5f;
            gameObject.AddComponent<GraphicRaycaster>();root=GetComponent<RectTransform>();
            if(!FindAnyObjectByType<EventSystem>())
            {var events=new GameObject("RiverEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            BuildTitle();BuildHud();BuildPause();BuildEnd();BuildSettings();
            fade=Scrim(root,"SceneTransition",0);fade.raycastTarget=false;
        }
        RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition=new Vector2(x+w/2-Width/2,Height/2-y-h/2);r.sizeDelta=new Vector2(w,h);return r;
        }
        UnityEngine.UI.Image Image(Transform parent,string name,float x,float y,float w,float h,Color color,Sprite sprite=null,float radius=0)
        {
            var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;
            if(sprite)image.sprite=sprite;else if(radius>0)FigmaUIAssets.Round(image,radius);return image;
        }
        GameObject Layer(string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(root,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r.gameObject;
        }
        UnityEngine.UI.Image Scrim(Transform parent,string name,float alpha)
        {
            var image=Image(parent,name,0,0,Width,Height,new Color(0,0,0,alpha));
            var r=image.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;image.raycastTarget=true;return image;
        }
        TextMeshProUGUI Text(Transform parent,string name,string copy,float x,float y,float w,float h,float size,bool center=true,bool normal=false,Color? color=null)
        {
            float boxHeight=Mathf.Max(h,size*1.4f);
            var text=Rect(parent,name,x,y+(h-boxHeight)/2,w,boxHeight).gameObject.AddComponent<TextMeshProUGUI>();
            text.font=normal?regular:semibold;text.text=copy;text.fontSize=size;text.color=color??Color.black;
            text.characterSpacing=-3;text.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode=TextWrappingModes.NoWrap;text.raycastTarget=false;return text;
        }
        UnityEngine.UI.Button Button(Transform parent,string name,string label,float x,float y,float w,float h,float size,Action action,float radius=10,bool invisible=false)
        {
            var r=Rect(parent,name,x,y-(Mathf.Max(44,h)-h)/2,w,Mathf.Max(44,h));
            var target=r.gameObject.AddComponent<UnityEngine.UI.Image>();target.color=Color.clear;target.raycastTarget=true;
            var visual=new GameObject("Background",typeof(RectTransform),typeof(UnityEngine.UI.Image));var vr=visual.GetComponent<RectTransform>();vr.SetParent(r,false);vr.sizeDelta=new Vector2(w,h);
            var image=visual.GetComponent<UnityEngine.UI.Image>();image.color=invisible?Color.clear:Grey;image.raycastTarget=false;
            if(!invisible)FigmaUIAssets.Round(image,radius);
            var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;var colors=button.colors;
            colors.normalColor=Color.white;colors.highlightedColor=new Color(1.08f,1.08f,1.08f);colors.selectedColor=new Color(.94f,.94f,.94f);
            colors.pressedColor=new Color(.78f,.78f,.78f);colors.fadeDuration=.1f;button.colors=colors;
            button.onClick.AddListener(()=>{game.Sound.Play("click");action?.Invoke();});
            var text=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(r,false);
            var tr=text.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=Vector2.zero;tr.offsetMax=Vector2.zero;
            var t=text.GetComponent<TextMeshProUGUI>();t.font=semibold;t.text=label;t.fontSize=size;t.characterSpacing=-3;t.color=Color.black;t.alignment=TextAlignmentOptions.Center;
            t.textWrappingMode=TextWrappingModes.NoWrap;t.raycastTarget=false;return button;
        }
        void BuildTitle()
        {
            title=Layer("TitleScreen");var p=title.transform;
            Image(p,"TitleBacking",31,223.8f,515.747f,311.557f,Palette.Alpha(Teal,PanelOpacity),radius:38.345f);
            // Source image and its -60 degree transform are from the Figma mask node.
            var clip=Image(p,"TitleFishClip",19.496f,204.628f,527.251f,331.209f,Color.white,radius:38.345f);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var node=Rect(clip.transform,"TitleFishTransform",0,0,386.331f,193.166f);
            node.anchorMin=node.anchorMax=new Vector2(0,1);node.pivot=new Vector2(0,1);
            node.anchoredPosition=new Vector2(450.408f-19.496f,-(196-204.628f));node.localRotation=Quaternion.Euler(0,0,-60);
            var fish=new GameObject("TitleFish",typeof(RectTransform),typeof(UnityEngine.UI.Image));var fr=fish.GetComponent<RectTransform>();fr.SetParent(node,false);
            fr.anchorMin=fr.anchorMax=new Vector2(0,1);fr.pivot=new Vector2(0,1);fr.anchoredPosition=new Vector2(-4.443f,2.55f);fr.sizeDelta=new Vector2(395.246f,202.081f);
            var fishImage=fish.GetComponent<UnityEngine.UI.Image>();fishImage.sprite=FigmaUIAssets.Sprite("MainFishMask");fishImage.material=FigmaUIAssets.Silhouette;fishImage.color=Palette.Hex("FF4C00");fishImage.raycastTarget=false;
            Text(p,"MainTitle","salmon",137.888f,264,290.467f,73.815f,71.898f);
            Text(p,"Subtitle","the way home",273.056f,347,130.375f,18.214f,19.173f,normal:true);
            Button(p,"BeginJourney","play",186.299f,381.496f,193.645f,45.056f,23.007f,game.StartJourney,9.107f);
            Button(p,"OpenSettings","settings",186.299f,442.849f,193.645f,45.056f,23.007f,OpenSettings,9.107f);
        }
        void BuildHud()
        {
            hud=Layer("JourneyHUD");var p=hud.transform;
            Image(p,"EnergyBacking",13,11,160,92.113f,Palette.Alpha(Teal,PanelOpacity),radius:27.468f);
            var empty=Image(p,"EnergyEmpty",23.61f,16.786f,138.781f,72.583f,Grey,FigmaUIAssets.Sprite("EnergyFishMask"));empty.material=FigmaUIAssets.Silhouette;
            energy=Image(p,"EnergyFill",23.61f,16.786f,138.781f,72.583f,Orange,FigmaUIAssets.Sprite("EnergyFishMask"));energy.material=FigmaUIAssets.Silhouette;
            energy.type=UnityEngine.UI.Image.Type.Filled;energy.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;energy.fillOrigin=0;
            Text(p,"EnergyLabel","energy",54.69f,87.62f,76.62f,10.704f,13.734f);
            Image(p,"PauseBacking",1308,8,60,35.921f,Palette.Alpha(Teal,PanelOpacity),radius:18);
            var pauseButton=Button(p,"Pause","II",1308,8,60,35.921f,28.571f,game.TogglePause,invisible:true);
            pauseButton.GetComponentInChildren<TextMeshProUGUI>().color=Grey;
            Image(p,"JourneyTrack",Width/2-96,35,192,3,new Color(1,1,1,.3f));
            progress=Image(p,"JourneyFill",Width/2-96,35,192,3,new Color(1,1,1,.75f));
            progress.rectTransform.pivot=new Vector2(0,.5f);progress.rectTransform.anchoredPosition-=new Vector2(96,0);
            hintBacking=Image(p,"HintBacking",Width/2-340,700,680,42,Palette.Alpha(Teal,PanelOpacity),radius:12);
            hint=Text(p,"Hint","",Width/2-320,704,640,34,21);
            if(Application.isMobilePlatform||Touchscreen.current!=null)
            {
                var left=Button(p,"HoldLeft","<",32,665,70,60,26,null,12);left.gameObject.AddComponent<HoldButton>().Changed=v=>game.Salmon.LeftHeld=v;
                var right=Button(p,"HoldRight",">",116,665,70,60,26,null,12);right.gameObject.AddComponent<HoldButton>().Changed=v=>game.Salmon.RightHeld=v;
                var leap=Button(p,"HoldLeap","leap",1224,665,118,60,26,null,12);leap.gameObject.AddComponent<HoldButton>().Changed=v=>game.Salmon.LeapHeld=v;
            }
        }
        void BuildPause()
        {
            pause=Layer("PauseScreen");var p=pause.transform;Scrim(p,"PauseScrim",.2f);
            Image(p,"PauseBacking",288,166,798,482.063f,Palette.Alpha(Teal,PanelOpacity),radius:59.331f);
            Text(p,"PauseTitle","pause.",536.448f,211.981f,301.846f,76.707f,74.714f);
            Button(p,"Resume","resume",582.429f,349.926f,209.883f,48.834f,24.937f,game.TogglePause,9.871f);
            Button(p,"Options","settings",582.429f,410.189f,209.883f,48.834f,24.937f,OpenSettings,9.871f);
            Button(p,"Checkpoint","retry",582.429f,470.453f,209.883f,48.834f,24.937f,game.RetryCheckpoint,9.871f);
            Button(p,"Title","menu",582.429f,530.716f,209.883f,48.834f,24.937f,game.GoTitle,9.871f);
        }
        void BuildEnd()
        {
            ended=Layer("JourneyEnded");var p=ended.transform;Scrim(p,"EndingScrim",.18f);
            loseContent=EndGroup(p,"LoseContent");var l=loseContent.transform;
            Image(l,"GameOverBacking",365,192,645,389.539f,Palette.Alpha(Teal,PanelOpacity),radius:63.469f);
            Text(l,"EndingTitle","game over.",456.236f,218,461.734f,100,79.925f);
            Text(l,"EndingStory","take some rest.",560.959f,338,253.081f,28,32.991f);
            Button(l,"TryAgain","retry",548.266f,387.166f,277.675f,64.608f,32.991f,game.RetryCheckpoint,13.059f);
            Button(l,"EndTitle","menu",548.266f,466.895f,277.675f,64.608f,32.991f,game.GoTitle,13.059f);
            winContent=EndGroup(p,"WinContent");var w=winContent.transform;
            Image(w,"WinBacking",378,200,617.615f,373,Palette.Alpha(Teal,PanelOpacity),radius:60.774f);
            Text(w,"EndingTitle","you win !",465.363f,225,442.13f,94,76.532f);
            Text(w,"EndingStory","the next generation begins",488.912f,344,395.79f,28,31.59f);
            Button(w,"TryAgain","play again",553.485f,386.88f,265.886f,61.865f,31.59f,game.StartJourney,12.505f);
            Button(w,"EndTitle","menu",553.485f,463.223f,265.886f,61.865f,31.59f,game.GoTitle,12.505f);
        }
        GameObject EndGroup(Transform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r.gameObject;
        }
        void BuildSettings()
        {
            settings=Layer("SoundAndAccessibility");var p=settings.transform;Scrim(p,"SettingsScrim",.22f);
            Image(p,"SettingsBacking",289,142,796,537,new Color(1,1,1,PanelOpacity),FigmaUIAssets.Sprite("SettingsPanel"));
            Text(p,"SettingsTitle","settings",520.588f,189.917f,336.245f,85.448f,83.229f);
            Button(p,"CloseSettings","back",328,174,65,24,30.588f,CloseSettings,invisible:true);
            Text(p,"MusicLabel","music",542.894f,298.143f,194.678f,27.198f,33.046f,false);
            VolumeSlider(p,"MusicSlider",542.894f,331.189f,289.154f,42.96f,game.Sound.MusicGain,game.Sound.SetMusic);
            Text(p,"EffectsLabel","effects",543.72f,391.498f,194.678f,27.198f,33.046f,false);
            VolumeSlider(p,"EffectsSlider",544.546f,426.197f,289.154f,42.96f,game.Sound.SfxGain,game.Sound.SetSfx);
            Text(p,"SoundLabel","sound",544.546f,507.986f,194.678f,27.198f,33.046f,false);
            soundOn=Pill(p,"SoundToggle",775.043f,507.986f,57.005f,28.089f,()=>game.Sound.ToggleMute());
        }
        void VolumeSlider(Transform parent,string name,float x,float y,float w,float h,float value,Action<float> changed)
        {
            var track=Image(parent,name,x,y,w,h,Grey,radius:13.599f);track.raycastTarget=true;
            var slider=track.gameObject.AddComponent<UnityEngine.UI.Slider>();slider.minValue=0;slider.maxValue=1;slider.direction=UnityEngine.UI.Slider.Direction.LeftToRight;
            var fillArea=new GameObject("FillArea",typeof(RectTransform),typeof(RectMask2D));var area=fillArea.GetComponent<RectTransform>();area.SetParent(track.transform,false);
            area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;area.offsetMin=area.offsetMax=Vector2.zero;
            var fill=new GameObject("Fill",typeof(RectTransform),typeof(UnityEngine.UI.Image));var fr=fill.GetComponent<RectTransform>();fr.SetParent(area,false);
            fr.anchorMin=fr.anchorMax=new Vector2(0,.5f);fr.pivot=new Vector2(0,.5f);fr.sizeDelta=new Vector2(w,h);
            var image=fill.GetComponent<UnityEngine.UI.Image>();image.color=Orange;image.raycastTarget=false;FigmaUIAssets.Round(image,13.599f);
            slider.fillRect=area;slider.targetGraphic=track;slider.transition=Selectable.Transition.None;slider.value=value;
            slider.onValueChanged.AddListener(v=>changed(v));
        }
        UnityEngine.UI.Image Pill(Transform parent,string name,float x,float y,float w,float h,Action action)
        {
            var button=Button(parent,name,"",x,y,w,h,1,action,13.599f);var bg=button.transform.Find("Background").GetComponent<UnityEngine.UI.Image>();bg.color=Grey;
            var on=new GameObject("On",typeof(RectTransform),typeof(UnityEngine.UI.Image));var r=on.GetComponent<RectTransform>();r.SetParent(button.transform,false);r.sizeDelta=new Vector2(w,h);
            var image=on.GetComponent<UnityEngine.UI.Image>();image.sprite=FigmaUIAssets.Sprite("SoundPill");image.color=Color.white;image.raycastTarget=false;return image;
        }
        public void OpenSettings(){if(game.State==SalmonGame.RunState.Playing)game.TogglePause();settingsOpen=true;}
        public void CloseSettings(){settingsOpen=false;PlayerPrefs.Save();}
        public void Transition(){fading=.3f;}
        public void Refresh()
        {
            title.SetActive(game.State==SalmonGame.RunState.Title);hud.SetActive(game.State==SalmonGame.RunState.Playing);
            pause.SetActive(game.State==SalmonGame.RunState.Paused&&!settingsOpen);
            bool won=game.State==SalmonGame.RunState.Won;ended.SetActive(won||game.State==SalmonGame.RunState.Exhausted);
            winContent.SetActive(won);loseContent.SetActive(!won);settings.SetActive(settingsOpen);
            energy.fillAmount=game.Salmon.Stamina/100;progress.rectTransform.sizeDelta=new Vector2(192*game.Progress,3);
            soundOn.enabled=!game.Sound.Muted;
            string copy=game.Salmon.Stamina<25&&!game.Salmon.Resting?"rest in quiet water":game.MessageRemaining>0?game.Message:"";
            hint.text=copy;bool visible=copy.Length>0;hint.gameObject.SetActive(visible);hintBacking.gameObject.SetActive(visible);
            if(visible)hintBacking.rectTransform.sizeDelta=new Vector2(Mathf.Min(680,hint.preferredWidth+34),42);
            if(fading>0)fading-=Time.unscaledDeltaTime;fade.color=new Color(0,0,0,Mathf.Max(0,fading)/.3f*.3f);
        }
        public static string FormatTime(float seconds)=>((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");
    }
}
