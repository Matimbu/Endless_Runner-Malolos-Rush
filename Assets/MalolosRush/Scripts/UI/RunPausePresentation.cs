using TMPro;
using UnityEngine;

/// <summary>Reading hints, an edge vignette and the shared real-time resume countdown.</summary>
public sealed class RunPausePresentation : MonoBehaviour
{
    RectTransform design, reading, countdown, prompt;
    TMP_Text promptText, number;
    UnityEngine.UI.RawImage vignette;
    Texture2D vignetteTexture;
    public bool Counting { get; private set; }

    public static RunPausePresentation Create(Transform owner)
    {
        var go = new GameObject("RunPausePresentation", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        go.transform.SetParent(owner, false);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 25000;
        var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(760, 1400); scaler.matchWidthOrHeight = .5f;
        var view = go.AddComponent<RunPausePresentation>(); view.Build(); return view;
    }
    void Build()
    {
        design = MalolosUI.DesignRoot((RectTransform)transform, "PauseDesign", out float height);
        reading = MalolosUI.Rect(design, "ReadingPaused"); MalolosUI.Stretch(reading);
        var edge = new GameObject("Vignette", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
        edge.transform.SetParent(reading, false);
        vignette = edge.GetComponent<UnityEngine.UI.RawImage>();
        MalolosUI.Stretch((RectTransform)edge.transform, -MalolosUI.Bleed(design));
        vignette.raycastTarget = false;
        vignetteTexture = new Texture2D(128,128,TextureFormat.RGBA32,false);
        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[128*128];
        for(int y=0;y<128;y++) for(int x=0;x<128;x++)
        {
            float radius = new Vector2((x-63.5f)/63.5f,(y-63.5f)/63.5f).magnitude;
            pixels[y*128+x] = new Color(.025f,.04f,.09f, Mathf.SmoothStep(0,.78f,Mathf.InverseLerp(.35f,1.25f,radius)));
        }
        vignetteTexture.SetPixels(pixels); vignetteTexture.Apply(); vignette.texture = vignetteTexture;
        var pause = MalolosUI.Rect(reading, "PauseSymbol");
        MalolosUI.PlaceC(pause,380,height*.52f,92,106);
        for(int i=0;i<2;i++)
        {
            var bar=MalolosUI.Img(pause,"Bar",MalolosUI.Rounded,new Color(1,1,1,.85f));
            bar.pixelsPerUnitMultiplier=4;
            MalolosUI.PlaceC(bar.rectTransform,24+i*44,53,25,90);
        }
        var label=MalolosUI.Text(reading,"PAUSED FOR READING",28,MalolosUI.TitleFont,Color.white);
        MalolosUI.Outlined(label,.2f,.4f); MalolosUI.PlaceC(label.rectTransform,380,height*.52f+85,600,48);
        prompt=MalolosUI.Img(design,"ReadingPrompt",MalolosUI.Rounded,new Color(.08f,.13f,.25f,.9f)).rectTransform;
        float safeBottom=Screen.height>0 ? Screen.safeArea.yMin/Screen.height*height:0;
        MalolosUI.PlaceC(prompt,380,height-safeBottom-150,620,74);
        promptText=MalolosUI.Text(prompt,"Tap screen to pause and read",29,MalolosUI.BodyFont,Color.white);
        MalolosUI.Fill(promptText,14,14);
        countdown=MalolosUI.Img(design,"ResumeCountdown",null,new Color(.025f,.04f,.09f,.4f),true).rectTransform;
        MalolosUI.Stretch(countdown,-MalolosUI.Bleed(design));
        number=MalolosUI.Text(countdown,"3",180,MalolosUI.TitleFont,Color.white);
        MalolosUI.Outlined(number,.25f,1); MalolosUI.Stretch(number.rectTransform);
        var ready=MalolosUI.Text(countdown,"GET READY",38,MalolosUI.TitleFont,Color.white);
        MalolosUI.PlaceC(ready.rectTransform,countdown.rect.width/2,countdown.rect.height/2+135,600,70);
        SetReading(false,false); countdown.gameObject.SetActive(false);
    }
    public void SetReading(bool visible,bool paused,int secondsLeft=-1)
    {
        reading.gameObject.SetActive(visible && paused && !Counting);
        prompt.gameObject.SetActive(visible && !Counting);
        // 7 Dec: a reading pause continues by itself; the prompt shows the seconds left
        string text=paused ? (secondsLeft>0 ? "Continuing in "+secondsLeft+" · tap to go now" : "Tap screen to continue") : "Tap screen to pause and read";
        if(promptText.text!=text) promptText.text=text;
    }
    public void ShowCount(int value)
    {
        Counting=true; SetReading(false,false); countdown.gameObject.SetActive(true); number.text=value.ToString();
    }
    public void HideCount() { Counting=false; countdown.gameObject.SetActive(false); }
    void OnDestroy() { if(vignetteTexture!=null) Destroy(vignetteTexture); }
}
