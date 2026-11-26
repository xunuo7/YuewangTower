using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

public static class TraditionalUIAuthoring
{
    private static GameUITheme theme;
    private static TMP_FontAsset font;
    private static readonly Color Ink = new Color32(49,45,38,255), Muted = new Color32(112,101,83,255), Red = new Color32(142,57,43,255);
    private static void Record(Component c)
    {
        EditorUtility.SetDirty(c);
        if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
    }
    private static T Field<T>(Object o,string name) where T:Object => (T)new SerializedObject(o).FindProperty(name).objectReferenceValue;
    private static void FontBinding(Object o,string name)
    {
        var so=new SerializedObject(o);so.FindProperty(name).objectReferenceValue=theme.textFont;so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Layout(RectTransform r,float x,float y,float w,float h)
    {
        r.localScale=Vector3.one;r.localRotation=Quaternion.identity;r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);Record(r);
    }
    private static Sprite deckledFrame, inkBrushSweep, sealBadge, scrollRoller;
    private static Sprite Ornate(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/TraditionalUI/Ornate/" + name + ".png");
    private static void Sheet(Transform t,bool visible=true)
    {
        var image=t.GetComponent<Image>();var sprite=visible?(deckledFrame??theme.paper):null;
        image.sprite=sprite;image.material=null;image.overrideSprite=null;
        image.type=sprite!=null&&sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
        image.color=visible?Color.white:Color.clear;image.raycastTarget=visible;Record(image);
    }
    private static void Type(TMP_Text t,string content,int size,Color color)
    {
        t.font=font;t.fontSize=size;t.fontStyle=FontStyles.Normal;t.characterSpacing=0;t.color=color;
        if(content!=null)t.text=content;Record(t);
    }
    private static void Button(Button b,Transform parent,string label,float x,float y,float w,float h,bool primary=false,bool darkBrush=false)
    {
        b.transform.SetParent(parent,false);Layout((RectTransform)b.transform,x,y,w,h);
        b.transition=Selectable.Transition.ColorTint;b.spriteState=default;
        var image=b.GetComponent<Image>();var brush=inkBrushSweep??theme.inkStroke;
        image.sprite=(primary||darkBrush)?brush:null;image.overrideSprite=null;image.material=null;
        image.type=image.sprite!=null&&image.sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
        image.color=primary?Red:darkBrush?new Color32(18,22,26,240):Color.clear;image.raycastTarget=true;Record(image);
        b.targetGraphic=image;Record(b);
        var text=b.GetComponentInChildren<TMP_Text>(true);Type(text,label,22,(primary||darkBrush)?new Color32(249,246,236,255):Ink);
        text.alignment=TextAlignmentOptions.Center;text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=new Vector2(8,0);text.rectTransform.offsetMax=new Vector2(-8,0);text.rectTransform.localScale=Vector3.one;Record(text.rectTransform);
    }
    private static Image ChildSprite(Transform parent,string name,Sprite sprite,Color color)
    {
        var existing=parent.Find(name);
        var go=existing!=null?existing.gameObject:new GameObject(name,typeof(RectTransform),typeof(Image));
        if(existing==null)go.transform.SetParent(parent,false);
        var image=go.GetComponent<Image>()??go.AddComponent<Image>();
        image.sprite=sprite;image.color=color;image.raycastTarget=false;
        image.type=sprite!=null&&sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
        Record(image);
        return image;
    }
    public static void PolishBindings()
    {
        theme=AssetDatabase.LoadAssetAtPath<GameUITheme>("Assets/Resources/TraditionalUI/Theme.asset");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SourceHanSerif/SourceHanSerifSC-Regular UI.asset");
        var main=EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        FontBinding(Object.FindFirstObjectByType<CutsceneService>(),"font");
        var prompt=Object.FindFirstObjectByType<NpcInteractionPrompt>();
        var panel=Field<GameObject>(prompt,"panel");var image=panel.GetComponent<Image>();image.sprite=theme.inkStroke;image.color=new Color(.15f,.14f,.12f,.85f);Record(image);
        Type(Field<TMP_Text>(prompt,"label"),null,22,new Color32(249,246,236,255));
        foreach(var dialogue in Object.FindObjectsByType<DialoguesModern>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var group=Field<GameObject>(dialogue,"choicesPanel");
            if(group!=null&&group.TryGetComponent<Image>(out var background)){background.color=Color.clear;background.raycastTarget=false;Record(background);}
            var choices=new SerializedObject(dialogue).FindProperty("choiceButtons");
            for(int i=0;i<choices.arraySize;i++)
            {
                var button=(Button)choices.GetArrayElementAtIndex(i).objectReferenceValue;if(button==null)continue;
                var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.94f,.88f,.77f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.82f,.75f,.63f);button.colors=colors;button.transition=Selectable.Transition.ColorTint;Record(button);
            }
        }
        EditorSceneManager.MarkSceneDirty(main);EditorSceneManager.SaveScene(main);
        var china=EditorSceneManager.OpenScene("Assets/Scenes/ChinaScene.unity");
        var kiln=Object.FindFirstObjectByType<Fire>();var flames=Field<GameObject>(kiln,"Fire_Object");var first=flames.transform.GetChild(0);Vector3 position=first.localPosition,scale=first.localScale;Quaternion rotation=first.localRotation;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ChinaScene/VFX_Fire_Floor_01.prefab");
        var linked=(GameObject)PrefabUtility.InstantiatePrefab(prefab,flames.transform);linked.transform.localPosition=position;linked.transform.localRotation=rotation;linked.transform.localScale=scale;Record(linked.transform);
        foreach(var audio in linked.GetComponentsInChildren<AudioSource>(true)){audio.enabled=false;Record(audio);}
        foreach(var child in flames.transform.Cast<Transform>().Where(t=>t!=linked.transform).ToArray())Object.DestroyImmediate(child.gameObject);
        EditorSceneManager.MarkSceneDirty(china);EditorSceneManager.SaveScene(china);AssetDatabase.SaveAssets();
        Debug.Log("TRADITIONAL_UI_BINDINGS_OK flame prefab count="+flames.transform.childCount);
    }
    public static void ImportOrnateSprites()
    {
        var borders = new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "ScrollBrocadeFrame", new Vector4(64, 64, 64, 64) },
            { "DeckledPaperFrame", new Vector4(48, 48, 48, 48) },
            { "ScrollRoller", new Vector4(64, 0, 64, 0) },
            { "NameplatePlaque", new Vector4(48, 16, 48, 16) },
            { "InkBrushSweep", new Vector4(48, 4, 48, 4) }
        };
        const string folder = "Assets/Resources/TraditionalUI/Ornate";
        if (!Directory.Exists(folder)) return;
        foreach (string file in Directory.GetFiles(folder, "*.png"))
        {
            string assetPath = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer == null) continue;
            string key = Path.GetFileNameWithoutExtension(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = key == "StormRainOverlay" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (borders.TryGetValue(key, out var border)) importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
    }

    public static void Apply()
    {
        ImportOrnateSprites();
        const string paperPath="Assets/Art/Sprites/TraditionalUI/Paper.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(paperPath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        Directory.CreateDirectory("Assets/Resources/TraditionalUI");
        theme=AssetDatabase.LoadAssetAtPath<GameUITheme>("Assets/Resources/TraditionalUI/Theme.asset");
        if(theme==null){theme=ScriptableObject.CreateInstance<GameUITheme>();AssetDatabase.CreateAsset(theme,"Assets/Resources/TraditionalUI/Theme.asset");}
        theme.paper=AssetDatabase.LoadAssetAtPath<Sprite>(paperPath);theme.inkStroke=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/横向水墨笔触.png");theme.textFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SourceHanSerif/SourceHanSerifSC-Regular.otf");theme.brushFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/TextMesh Pro/Fonts/OriginalSource/HYDiShengYingXiongTiJ_爱给网_aigei_com.ttf");EditorUtility.SetDirty(theme);
        const string fontPath="Assets/Fonts/SourceHanSerif/SourceHanSerifSC-Regular UI.asset";
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if(font==null)
        {
            font=TMP_FontAsset.CreateFontAsset(theme.textFont,48,6,GlyphRenderMode.SDFAA,2048,2048);
            font.name="SourceHanSerifSC-Regular UI";font.atlasPopulationMode=AtlasPopulationMode.Dynamic;font.isMultiAtlasTexturesEnabled=true;
            AssetDatabase.CreateAsset(font,fontPath);
            AssetDatabase.AddObjectToAsset(font.material,font);
            foreach(var atlas in font.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,font);
        }
        deckledFrame=Ornate("DeckledPaperFrame");inkBrushSweep=Ornate("InkBrushSweep");sealBadge=Ornate("SealBadge");scrollRoller=Ornate("ScrollRoller");
        var characters="制陶祈雨陶盏旧盏保留裂纹新盏不留裂纹工序壹贰叁塑形施釉入窑离开工坊釉色纹样请选择一种釉色青釉素盏水波雨纹流云纹陶盏出窑返回制陶坊再制一盏御览行程导卷越王楼舆图程收主线支线窑成晴光未散魂墨魇伏潮";
        foreach(string path in new[]{"Assets/Scripts/ChinaScene/button_cmd.cs","Assets/Scripts/ChinaScene/Compelete_End.cs","Assets/Scripts/ChinaScene/Print_Button.cs","Assets/Scripts/MainScene/UI/StoryObjectivePanel.cs"})characters+=File.ReadAllText(path);
        font.TryAddCharacters(new string(characters.Where(c=>c>32).Distinct().ToArray()));
        foreach(var atlas in font.atlasTextures)if(!AssetDatabase.Contains(atlas))AssetDatabase.AddObjectToAsset(atlas,font);
        EditorUtility.SetDirty(font);
        var main=EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        var inventory=Object.FindFirstObjectByType<InventoryMenu>();FontBinding(inventory,"titleFont");FontBinding(inventory,"bodyFont");
        FontBinding(Object.FindFirstObjectByType<BrushGameManager>(),"skillHintFont");FontBinding(Object.FindFirstObjectByType<MoYanBossHUD>(),"bodyFont");
        // 任务导览保持现有布局，只保留对话选项按钮底纹同步。
        foreach(var dialogue in Object.FindObjectsByType<DialoguesModern>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var choices=new SerializedObject(dialogue).FindProperty("choiceButtons");
            for(int i=0;i<choices.arraySize;i++)
            {
                var b=(Button)choices.GetArrayElementAtIndex(i).objectReferenceValue;
                if(b==null)continue;
                var image=b.GetComponent<Image>();image.sprite=theme.paper;image.material=null;image.color=Color.white;Record(image);
                Type(b.GetComponentInChildren<TMP_Text>(true),null,23,Ink);
            }
        }
        EditorSceneManager.MarkSceneDirty(main);EditorSceneManager.SaveScene(main);
        var china=EditorSceneManager.OpenScene("Assets/Scenes/ChinaScene.unity");
        var ui=Object.FindFirstObjectByType<button_cmd>();var paint=Object.FindFirstObjectByType<Print_Button>();var end=Object.FindFirstObjectByType<Compelete_End>();
        var layout=ui.transform.Find("WorkshopLayout");
        var uiSo=new SerializedObject(ui);uiSo.FindProperty("workshopLayout").objectReferenceValue=layout.gameObject;uiSo.ApplyModifiedPropertiesWithoutUndo();
        var header=layout.Find("Header");
        Layout((RectTransform)header,42,34,296,144);Sheet(header);
        var oldRule=header.Find("GoldRule");if(oldRule!=null)Object.DestroyImmediate(oldRule.gameObject);
        var headerSeal=ChildSprite(header,"KilnSeal",sealBadge,Color.white);Layout(headerSeal.rectTransform,24,18,34,34);
        var sealTextGo=headerSeal.transform.Find("Label")?.gameObject??new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));
        if(sealTextGo.transform.parent!=headerSeal.transform)sealTextGo.transform.SetParent(headerSeal.transform,false);
        var sealLabel=sealTextGo.GetComponent<TMP_Text>();sealLabel.rectTransform.anchorMin=Vector2.zero;sealLabel.rectTransform.anchorMax=Vector2.one;sealLabel.rectTransform.offsetMin=sealLabel.rectTransform.offsetMax=Vector2.zero;sealLabel.alignment=TextAlignmentOptions.Center;sealLabel.raycastTarget=false;Type(sealLabel,"窑",19,new Color32(249,246,236,255));
        var title=header.Find("Title").GetComponent<TMP_Text>();Layout(title.rectTransform,68,14,205,44);Type(title,"制陶",33,Ink);
        var task=Field<TMP_Text>(ui,"taskLabel");Layout(task.rectTransform,26,68,245,58);Type(task,null,19,Muted);
        var exit=layout.GetComponentInChildren<MiniGameExit>(true).GetComponent<Button>();Button(exit,layout,"离开工坊",1385,36,175,46,true);
        var steps=layout.Find("Steps");Layout((RectTransform)steps,42,264,254,296);Sheet(steps);
        var caption=steps.Find("Caption").GetComponent<TMP_Text>();Layout(caption.rectTransform,26,18,202,34);Type(caption,"工序",23,Ink);
        var stepLine=ChildSprite(steps,"BronzeConnector",null,new Color(.69f,.52f,.24f,.65f));Layout(stepLine.rectTransform,38,72,2,148);
        Button(Field<Button>(ui,"shapedButton"),steps,"壹 · 塑形",22,60,210,44);
        Button(Field<Button>(ui,"paintButton"),steps,"贰 · 施釉",22,120,210,44);
        Button(Field<Button>(ui,"fireButton"),steps,"叁 · 入窑",22,180,210,44);
        var order=steps.Find("Order").GetComponent<TMP_Text>();Layout(order.rectTransform,26,246,202,28);Type(order,"依次完成三道工序",15,Muted);
        var palette=layout.Find("GlazePalette");Layout((RectTransform)palette,1268,258,290,308);Sheet(palette);
        var paletteTitle=palette.Find("Caption").GetComponent<TMP_Text>();Layout(paletteTitle.rectTransform,26,18,238,34);Type(paletteTitle,"釉色 · 纹样",23,Ink);
        var choiceProperty=new SerializedObject(paint).FindProperty("choices");
        var labels=new[]{"青釉素盏","水波雨纹","流云纹"};var swatches=new[]{new Color(.31f,.51f,.43f),new Color(.24f,.45f,.42f),new Color(.62f,.56f,.36f)};
        for(int i=0;i<choiceProperty.arraySize;i++)
        {
            var b=(Button)choiceProperty.GetArrayElementAtIndex(i).objectReferenceValue;Button(b,palette,labels[i],22,66+i*58,246,44);
            var oldChip=b.transform.Find("GlazeSwatch");if(oldChip!=null)Object.DestroyImmediate(oldChip.gameObject);
            var chip=ChildSprite(b.transform,"GlazeSwatch",null,swatches[i]);Layout(chip.rectTransform,16,13,18,18);
        }
        var selected=Field<TMP_Text>(paint,"selectionLabel");Layout(selected.rectTransform,26,254,238,30);Type(selected,null,16,Muted);
        var footer=layout.Find("Guide");Layout((RectTransform)footer,435,762,730,110);Sheet(footer);
        var progress=Field<TMP_Text>(ui,"progressLabel");Layout(progress.rectTransform,50,16,630,26);Type(progress,null,18,Red);
        var bar=footer.Find("ProgressTrack").GetComponent<RectTransform>();Layout(bar,50,46,630,6);bar.GetComponent<Image>().color=new Color(.22f,.18f,.14f,.85f);
        bar.Find("Fill").GetComponent<Image>().color=new Color(.25f,.54f,.48f);
        var guide=Field<TMP_Text>(ui,"guideLabel");Layout(guide.rectTransform,50,58,630,44);Type(guide,null,17,Ink);
        var result=Field<GameObject>(end,"End");result.GetComponent<Image>().color=new Color(.05f,.045f,.035f,.62f);
        var card=result.transform.Find("ResultCard");var cardRect=(RectTransform)card;cardRect.sizeDelta=new Vector2(660,400);Record(cardRect);Sheet(card);
        var oldCardRule=card.Find("Rule");if(oldCardRule!=null)Object.DestroyImmediate(oldCardRule.gameObject);
        var topRoller=ChildSprite(card,"TopRoller",scrollRoller,Color.white);topRoller.rectTransform.anchorMin=new Vector2(0,1);topRoller.rectTransform.anchorMax=new Vector2(1,1);topRoller.rectTransform.pivot=new Vector2(.5f,.5f);topRoller.rectTransform.anchoredPosition=new Vector2(0,-2);topRoller.rectTransform.sizeDelta=new Vector2(16,18);Record(topRoller.rectTransform);
        var botRoller=ChildSprite(card,"BottomRoller",scrollRoller,Color.white);botRoller.rectTransform.anchorMin=new Vector2(0,0);botRoller.rectTransform.anchorMax=new Vector2(1,0);botRoller.rectTransform.pivot=new Vector2(.5f,.5f);botRoller.rectTransform.anchoredPosition=new Vector2(0,2);botRoller.rectTransform.sizeDelta=new Vector2(16,18);Record(botRoller.rectTransform);
        var cardSeal=ChildSprite(card,"ResultSeal",sealBadge,Color.white);cardSeal.rectTransform.anchorMin=cardSeal.rectTransform.anchorMax=cardSeal.rectTransform.pivot=new Vector2(.5f,1);cardSeal.rectTransform.anchoredPosition=new Vector2(0,-26);cardSeal.rectTransform.sizeDelta=new Vector2(50,50);Record(cardSeal.rectTransform);
        var cardSealGo=cardSeal.transform.Find("Label")?.gameObject??new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));
        if(cardSealGo.transform.parent!=cardSeal.transform)cardSealGo.transform.SetParent(cardSeal.transform,false);
        var cardSealLabel=cardSealGo.GetComponent<TMP_Text>();cardSealLabel.rectTransform.anchorMin=Vector2.zero;cardSealLabel.rectTransform.anchorMax=Vector2.one;cardSealLabel.rectTransform.offsetMin=cardSealLabel.rectTransform.offsetMax=Vector2.zero;cardSealLabel.alignment=TextAlignmentOptions.Center;cardSealLabel.raycastTarget=false;Type(cardSealLabel,"窑成",17,new Color32(249,246,236,255));
        var resultTitle=card.Find("Title").GetComponent<TMP_Text>();Layout(resultTitle.rectTransform,40,86,580,50);resultTitle.alignment=TextAlignmentOptions.Center;Type(resultTitle,"陶盏出窑",32,Ink);
        var detail=Field<TMP_Text>(end,"resultText");Layout(detail.rectTransform,50,144,560,146);detail.alignment=TextAlignmentOptions.Center;Type(detail,null,21,Ink);
        Button(Field<Button>(end,"end_Button"),card,"返回制陶坊",68,312,244,48,true);
        Button(Field<Button>(end,"retryButton"),card,"再制一盏",348,312,244,48,false,true);
        EditorSceneManager.MarkSceneDirty(china);EditorSceneManager.SaveScene(china);AssetDatabase.SaveAssets();
        Debug.Log("TRADITIONAL_UI_AUTHORED theme="+AssetDatabase.GetAssetPath(theme)+" font="+AssetDatabase.GetAssetPath(font));
    }
}
