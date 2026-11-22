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
    private static void Sheet(Transform t,bool visible=true)
    {
        var image=t.GetComponent<Image>();image.sprite=visible?theme.paper:null;image.material=null;image.overrideSprite=null;image.type=Image.Type.Simple;
        image.color=visible?Color.white:Color.clear;image.raycastTarget=visible;Record(image);
    }
    private static void Type(TMP_Text t,string content,int size,Color color)
    {
        t.font=font;t.fontSize=size;t.fontStyle=FontStyles.Normal;t.characterSpacing=0;t.color=color;
        if(content!=null)t.text=content;Record(t);
    }
    private static void Button(Button b,Transform parent,string label,float x,float y,float w,float h,bool primary=false)
    {
        b.transform.SetParent(parent,false);Layout((RectTransform)b.transform,x,y,w,h);
        b.transition=Selectable.Transition.ColorTint;b.spriteState=default;
        var image=b.GetComponent<Image>();image.sprite=primary?theme.inkStroke:null;image.overrideSprite=null;image.material=null;
        image.color=primary?Red:Color.clear;image.raycastTarget=true;Record(image);
        b.targetGraphic=image;Record(b);
        var text=b.GetComponentInChildren<TMP_Text>(true);Type(text,label,22,primary?new Color32(249,246,236,255):Ink);
        text.alignment=TextAlignmentOptions.Center;text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=new Vector2(8,0);text.rectTransform.offsetMax=new Vector2(-8,0);text.rectTransform.localScale=Vector3.one;Record(text.rectTransform);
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
    public static void Apply()
    {
        const string paperPath="Assets/Art/Sprites/TraditionalUI/Paper.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(paperPath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        Directory.CreateDirectory("Assets/Resources/TraditionalUI");
        theme=AssetDatabase.LoadAssetAtPath<GameUITheme>("Assets/Resources/TraditionalUI/Theme.asset");
        if(theme==null){theme=ScriptableObject.CreateInstance<GameUITheme>();AssetDatabase.CreateAsset(theme,"Assets/Resources/TraditionalUI/Theme.asset");}
        theme.paper=AssetDatabase.LoadAssetAtPath<Sprite>(paperPath);theme.inkStroke=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/横向水墨笔触.png");theme.textFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SourceHanSerif/SourceHanSerifSC-Regular.otf");EditorUtility.SetDirty(theme);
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
        var characters="制陶祈雨陶盏旧盏保留裂纹新盏不留裂纹工序塑形施釉入窑离开工坊釉色纹样请选择一种釉色青釉素盏水波雨纹流云纹陶盏出窑返回制陶坊再制一盏";
        foreach(string path in new[]{"Assets/Scripts/ChinaScene/button_cmd.cs","Assets/Scripts/ChinaScene/Compelete_End.cs","Assets/Scripts/ChinaScene/Print_Button.cs","Assets/Scripts/MainScene/UI/StoryObjectivePanel.cs"})characters+=File.ReadAllText(path);
        font.TryAddCharacters(new string(characters.Where(c=>c>32).Distinct().ToArray()));
        foreach(var atlas in font.atlasTextures)if(!AssetDatabase.Contains(atlas))AssetDatabase.AddObjectToAsset(atlas,font);
        EditorUtility.SetDirty(font);
        var main=EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        var inventory=Object.FindFirstObjectByType<InventoryMenu>();FontBinding(inventory,"titleFont");FontBinding(inventory,"bodyFont");
        FontBinding(Object.FindFirstObjectByType<BrushGameManager>(),"skillHintFont");FontBinding(Object.FindFirstObjectByType<MoYanBossHUD>(),"bodyFont");
        var objectives=Object.FindFirstObjectByType<StoryObjectivePanel>();var panel=Field<GameObject>(objectives,"panel");
        var r=(RectTransform)panel.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new Vector2(-32,-112);r.sizeDelta=new Vector2(320,350);Record(r);
        Sheet(panel.transform);var objectiveText=Field<TMP_Text>(objectives,"objectivesText");Layout(objectiveText.rectTransform,20,20,280,268);Type(objectiveText,null,22,Ink);
        var save=Field<TMP_Text>(objectives,"saveText");Layout(save.rectTransform,20,298,280,42);Type(save,null,16,Muted);
        // 对话保留现有立绘与主面板，只调整新增选项的字体和按钮底纹。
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
        var layout=ui.transform.Find("WorkshopLayout");var header=layout.Find("Header");
        Layout((RectTransform)header,45,38,295,145);Sheet(header);
        Object.DestroyImmediate(header.Find("GoldRule").gameObject);
        var title=header.Find("Title").GetComponent<TMP_Text>();Layout(title.rectTransform,24,15,250,44);Type(title,"制陶",34,Ink);
        var task=Field<TMP_Text>(ui,"taskLabel");Layout(task.rectTransform,25,69,245,58);Type(task,null,20,Muted);
        var exit=header.GetComponentInChildren<MiniGameExit>(true).GetComponent<Button>();Button(exit,layout,"离开工坊",1405,40,150,44,true);
        var steps=layout.Find("Steps");Layout((RectTransform)steps,45,288,250,270);Sheet(steps);
        var caption=steps.Find("Caption").GetComponent<TMP_Text>();Layout(caption.rectTransform,22,12,205,35);Type(caption,"工序",23,Ink);
        Button(Field<Button>(ui,"shapedButton"),steps,"塑形",20,57,210,43);
        Button(Field<Button>(ui,"paintButton"),steps,"施釉",20,113,210,43);
        Button(Field<Button>(ui,"fireButton"),steps,"入窑",20,169,210,43);
        var order=steps.Find("Order").GetComponent<TMP_Text>();Layout(order.rectTransform,22,225,210,30);Type(order,"依次完成三道工序",16,Muted);
        var palette=layout.Find("GlazePalette");Layout((RectTransform)palette,1270,288,285,295);Sheet(palette);
        var paletteTitle=palette.Find("Caption").GetComponent<TMP_Text>();Layout(paletteTitle.rectTransform,22,12,245,36);Type(paletteTitle,"釉色 / 纹样",23,Ink);
        var choiceProperty=new SerializedObject(paint).FindProperty("choices");
        var labels=new[]{"青釉素盏","水波雨纹","流云纹"};var swatches=new[]{new Color(.31f,.51f,.43f),new Color(.28f,.45f,.42f),new Color(.62f,.58f,.43f)};
        for(int i=0;i<choiceProperty.arraySize;i++)
        {
            var b=(Button)choiceProperty.GetArrayElementAtIndex(i).objectReferenceValue;Button(b,palette,labels[i],20,63+i*58,245,43);
            var chip=new GameObject("GlazeSwatch",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();chip.SetParent(b.transform,false);Layout(chip,14,12,14,20);chip.GetComponent<Image>().color=swatches[i];chip.GetComponent<Image>().raycastTarget=false;
        }
        var selected=Field<TMP_Text>(paint,"selectionLabel");Layout(selected.rectTransform,22,245,245,32);Type(selected,null,17,Muted);
        var footer=layout.Find("Guide");Layout((RectTransform)footer,450,768,700,102);Sheet(footer);
        var progress=Field<TMP_Text>(ui,"progressLabel");Layout(progress.rectTransform,22,8,656,27);Type(progress,null,18,Red);
        var bar=footer.Find("ProgressTrack").GetComponent<RectTransform>();Layout(bar,22,39,656,2);bar.GetComponent<Image>().color=new Color(.5f,.45f,.35f,.25f);
        bar.Find("Fill").GetComponent<Image>().color=Red;
        var guide=Field<TMP_Text>(ui,"guideLabel");Layout(guide.rectTransform,22,48,656,46);Type(guide,null,18,Ink);
        var result=Field<GameObject>(end,"End");result.GetComponent<Image>().color=new Color(.05f,.045f,.035f,.58f);
        var card=result.transform.Find("ResultCard");var cardRect=(RectTransform)card;cardRect.sizeDelta=new Vector2(680,420);Record(cardRect);Sheet(card);
        Object.DestroyImmediate(card.Find("Rule").gameObject);
        var resultTitle=card.Find("Title").GetComponent<TMP_Text>();Layout(resultTitle.rectTransform,40,32,600,55);Type(resultTitle,"陶盏出窑",32,Ink);
        var detail=Field<TMP_Text>(end,"resultText");Layout(detail.rectTransform,40,108,600,155);Type(detail,null,23,Ink);
        Button(Field<Button>(end,"end_Button"),card,"返回制陶坊",40,322,275,54,true);
        Button(Field<Button>(end,"retryButton"),card,"再制一盏",365,322,275,54);
        EditorSceneManager.MarkSceneDirty(china);EditorSceneManager.SaveScene(china);AssetDatabase.SaveAssets();
        Debug.Log("TRADITIONAL_UI_AUTHORED theme="+AssetDatabase.GetAssetPath(theme)+" font="+AssetDatabase.GetAssetPath(font));
    }
}
