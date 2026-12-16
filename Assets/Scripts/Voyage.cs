// SPDX-License-Identifier: Apache-2.0
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Site = Passage.Site;
using Status = Passage.Status;

public sealed class Voyage : MonoBehaviour
{
    const string SaveKey = "voyage.v1";
    static readonly string[] Names = { "采集", "木坊", "灵田", "星阁", "引航灯", "归元殿" };
    static readonly string[] Detail = {
        "选建筑，再点空地。每昼可建一座，也可以采集。",
        "每日木材 +2，紧邻归元殿再 +1。",
        "每日口粮 +2，紧邻木坊再 +1。甘霖额外 +2。",
        "每日灵光 +2，紧邻灵田再 +2。顺风额外 +2。",
        "抵达必备。每座使风暴少消耗 1 份口粮。",
        "每日木材 +1。相邻仅计算上下左右。"
    };
    static readonly string[] Outputs = {"","产木","产粮","聚光","护航"};
    static readonly string[] Tides = { "晴海", "甘霖", "顺风", "风暴" };
    static readonly string[] Effects = { "海面平静", "每块田额外 +2 粮", "每座阁额外 +2 光", "额外耗粮，最多 3" };
    Passage game, undo;
    Island island;
    Site chosen;
    bool chart, muted, gallery;
    string tip;
    float until;
    AudioSource source;
    AudioClip bell;
    Font face;
    Canvas canvas;
    readonly List<Graphic> elements = new List<Graphic>();
    int used;
    bool interactive;
    float width, height, scale;
    Vector2 cursor;
    string Key(int route) => "voyage.cleared." + route;

    void Awake()
    {
        Application.targetFrameRate = 60;
        gallery = System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-voyageGallery");
        face = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "SimHei"}, 24);
        island = new Island();
        canvas = new GameObject("Chart", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = island.Eye;
        canvas.planeDistance = 1;
        source = gameObject.AddComponent<AudioSource>();
        bell = AudioClip.Create("Bell", 24000, 1, 48000, false);
        var wave = new float[24000];
        for (int i=0; i<wave.Length; i++)
        {
            float t = i/48000f, a = t*2764.6f;
            wave[i] = .15f*Mathf.Min(1,t*120)*(Mathf.Sin(a)+.4f*Mathf.Sin(2.01f*a))*Mathf.Exp(-8*t);
        }
        bell.SetData(wave, 0);
        if (!gallery && PlayerPrefs.HasKey(SaveKey))
        {
            try
            {
                var save = JsonUtility.FromJson<Passage>(PlayerPrefs.GetString(SaveKey));
                if (save != null && save.Valid()) game = save;
            }
            catch (System.ArgumentException) { Debug.LogWarning("Invalid voyage save ignored."); }
        }
        game ??= new Passage();
        if (gallery) StartCoroutine(Gallery());
    }

    void Ring(float pitch)
    {
        if (muted || gallery) return;
        source.pitch = pitch;
        source.PlayOneShot(bell);
    }

    void Hint(string text) { tip = text; until = Time.time+2.2f; }
    void Save()
    {
        if (gallery) return;
        if (game.Result == Status.Arrived) PlayerPrefs.SetInt(Key(game.route),1);
        if (game.Result == Status.Sailing) PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(game));
        else PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    void Select(Site site)
    {
        if (game.built) { Hint("今日已建造，撤销后可重选"); return; }
        if (!game.Affordable(site)) { Hint("资源不足，可先采集或等待收成"); return; }
        chosen = site == chosen ? Site.Empty : site;
        until = 0;
        Ring(1.12f);
    }

    void Place(int index)
    {
        if (index < 0) return;
        var occupant = game.cells[index];
        if (occupant != Site.Empty) { Hint(Names[(int)occupant]+"   "+Detail[(int)occupant]); return; }
        if (chosen == Site.Empty) { Hint(game.built ? "今日已建造，点击行舟结算" : "先选择下方建筑或按 1 至 4"); return; }
        var before = game.Copy();
        if (game.Place(index,chosen))
        {
            undo = before;
            Hint(Names[(int)chosen]+"落成，已更新收成预报");
            chosen = Site.Empty;
            Ring(1.5f);
        }
    }

    void Cancel()
    {
        if (undo != null) { game = undo; undo = null; }
        chosen = Site.Empty;
        until = 0;
    }

    void Advance()
    {
        if (game.Result != Status.Sailing) return;
        if (chosen != Site.Empty) { Hint("请选择空地，或右键取消选中"); return; }
        game.Sail();
        undo = null;
        until = 0;
        Save();
        Ring(game.Result == Status.Arrived ? 2 : .85f);
    }

    void Begin(int route)
    {
        game = new Passage(route);
        undo = null;
        chart = false;
        Cancel();
        Save();
        Ring(1);
    }

    void Update()
    {
        scale = Mathf.Min(Screen.width/1440f,Screen.height/850f);
        width = Screen.width/scale;
        height = Screen.height/scale;
        cursor = new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/scale;
        bool active = !chart && game.Result == Status.Sailing;
        if (!gallery && active)
        {
            island.zoom = Mathf.Clamp(island.zoom-Input.mouseScrollDelta.y*1.4f,8,26);
            if (Input.GetMouseButton(1))
            {
                island.orbit += Input.GetAxis("Mouse X")*4;
                island.tilt = Mathf.Clamp(island.tilt-Input.GetAxis("Mouse Y")*3,25,78);
            }
            if (Input.GetKeyDown(KeyCode.Tab)) island.zoom = island.zoom > 17 ? 14 : 22;
        }
        float night = game.turn/(float)game.Days;
        island.Tick(game, active && chosen != Site.Empty, Mathf.SmoothStep(0,1,night));
        if (gallery)
        {
            cursor = new Vector2(-1,-1);
            island.hover = chosen == Site.Beacon ? 3 : -1;
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { chart = !chart; return; }
        if (!active) return;
        if (Input.GetMouseButtonDown(1)) { chosen = Site.Empty; until = 0; }
        if (Input.GetKeyDown(KeyCode.Z)) Cancel();
        for (int i=1; i<=4; i++)
            if (Input.GetKeyDown(KeyCode.Alpha0+i)) Select((Site)i);
        if (Input.GetKeyDown(KeyCode.Space)) { Advance(); return; }
        if (Input.GetMouseButtonDown(0) && cursor.y>102 && cursor.y<height-192 &&
            !(cursor.x<284 && cursor.y<462)) Place(island.hover);
    }

    const string Gold="FFD894", Paper="FFF4DB", Pale="B9D9CE", Jade="83EAC0", Ink="0C2931F2";
    static Color Hue(string h) { ColorUtility.TryParseHtmlString("#"+h,out var c); return c; }

    // Reuse UI objects across turns. Local coordinates have a top-left origin.
    T Element<T>(float x, float y, float w, float h, string color) where T : Graphic
    {
        if (used >= elements.Count || !(elements[used] is T))
        {
            if (used < elements.Count) Destroy(elements[used].gameObject);
            var go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetSiblingIndex(used);
            var item = go.GetComponent<T>();
            item.raycastTarget = false;
            var rect = item.rectTransform;
            rect.pivot = rect.anchorMin = rect.anchorMax = Vector2.up;
            if (used < elements.Count) elements[used] = item;
            else elements.Add(item);
        }
        var graphic = (T)elements[used++];
        if (!graphic.gameObject.activeSelf) graphic.gameObject.SetActive(true);
        graphic.rectTransform.anchoredPosition = new Vector2(x,-y);
        graphic.rectTransform.sizeDelta = new Vector2(w,h);
        graphic.color = Hue(color);
        return graphic;
    }

    void Box(float x,float y,float w,float h,string color)
    {
        Element<Image>(x,y,w,h,color);
    }

    void Sheet(float x,float y,float w,float h,string bg=Ink)
    {
        Box(x+2,y+5,w,h,"061A223E");
        Box(x,y,w,h,bg);
        Box(x,y,w,2,"ECC888BC");
    }

    void Text(float x,float y,float w,float h,string text,int size,string color=Paper,bool center=false,bool bold=false)
    {
        var label = Element<UnityEngine.UI.Text>(x,y,w,h,color);
        label.font = face;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = text;
    }

    bool Click(Rect r) => interactive && !gallery && Input.GetMouseButtonDown(0) && r.Contains(cursor);

    bool Button(float x,float y,float w,float h,string label,bool strong=false)
    {
        var r = new Rect(x,y,w,h);
        bool over = r.Contains(cursor);
        Box(x,y,w,h,strong ? (over ? "FFE2A4":"F3C275") : (over?"326460":"193F45"));
        Text(x,y,w,h,label,19,strong?"153033":Paper,true,true);
        return Click(r);
    }

    void Resource(float x,string title,int count,int delta,string color)
    {
        Text(x,32,57,46,title,18,Pale);
        Text(x+53,29,64,48,count.ToString(),29,color,false,true);
        Text(x+108,32,54,46,delta>=0?"+"+delta:delta.ToString(),17,delta<0?"FF9477":Jade);
    }

    void LateUpdate()
    {
        canvas.scaleFactor = scale;
        used = 0;
        DrawHud();
        for (int i=used; i<elements.Count; i++)
            if (elements[i].gameObject.activeSelf) elements[i].gameObject.SetActive(false);
    }

    void DrawHud()
    {
        float mid = width/2, bottom = height-134;
        interactive = !chart && game.Result == Status.Sailing;
        Sheet(30,24,244,73);
        Box(47,39,42,42,"B44C36");
        Text(47,39,42,42,"玄",26,Paper,true,true);
        Text(105,30,160,36,"山 海 仙 岛",25,Paper,false,true);
        Text(106,65,160,22,"X U A N W U    /    行 舟",13,Gold);
        Sheet(mid-274,24,548,65);
        var income = game.Result == Status.Sailing ? game.Yield() : (0,0,0);
        Resource(mid-244,"木材",game.timber,income.Item1,Paper);
        Resource(mid-67,"口粮",game.food,income.Item2,Gold);
        Resource(mid+110,"灵光",game.light,income.Item3,Jade);
        if(Button(width-238,24,92,48,muted?"静音":"音效")) { muted = !muted; Ring(1); }
        if(Button(width-136,24,106,48,"海 图")) { chart = true; return; }

        int day = Mathf.Min(game.turn,game.Days-1);
        Sheet(30,119,244,319);
        Text(51,136,200,28,$"航 线   0{game.route+1}    /    {Passage.Routes[game.route]}",17,Gold);
        Text(50,167,200,45,$"第 {day+1} 昼  /  {game.Days}",30,Paper,false,true);
        for(int i=0;i<game.Days;i++)
            Box(51+i*204f/game.Days,224,204f/game.Days-5,5,i<=day?Gold:"47656A");
        Text(51,244,200,32,$"引航灯     {game.Beacons} / {game.BeaconGoal}",21,game.Beacons>=game.BeaconGoal?Jade:Paper);
        Text(51,280,200,32,$"余   光     {game.light} / {game.LightGoal}",21,game.light>=game.LightGoal?Jade:Paper);
        Box(51,328,201,1,"91AC9D66");
        Text(51,342,200,30,"今日   "+Tides[(int)game.Weather(day)],19,Gold);
        Text(51,375,210,24,Effects[(int)game.Weather(day)],16,Pale);
        Text(51,400,210,24,day+1<game.Days ? "明日   "+Tides[(int)game.Weather(day+1)] : "今夜抵达",16,Pale);

        Sheet(mid-343,bottom-55,686,43,"092731E8");
        string msg = Time.time<until ? tip : game.built ? "本昼已建造，点击行舟结算。按 Z 可撤销。" : Detail[(int)chosen];
        if (chosen != Site.Empty && island.hover >= 0 && !chart && Time.time >= until)
        {
            var preview = game.Copy();
            if (preview.Place(island.hover,chosen))
            {
                preview.Sail();
                msg = $"建造{Names[(int)chosen]}后，本昼结余     木材 {preview.timber}     口粮 {preview.food}     灵光 {preview.light}";
                if (preview.food < 0) msg += "     即将断粮";
            }
        }
        Text(mid-338,bottom-55,676,43,msg,18,Paper,true);

        float left = mid-686;
        for(int i=1; i<=4; i++)
        {
            float x = left+(i-1)*242;
            var kind = (Site)i;
            var r = new Rect(x,bottom,232,104);
            bool ok = game.Affordable(kind) && !game.built;
            bool focused = chosen==kind || (r.Contains(cursor) && ok);
            Sheet(x,bottom,232,104,focused?"236354":"102D35F5");
            Box(x+16,bottom+16,30,30,focused?"E3BE7F":"315358");
            Text(x+16,bottom+16,30,30,i.ToString(),16,focused?"193538":Gold,true,true);
            Text(x+60,bottom+12,164,36,Names[i],23,ok?Paper:Pale,false,true);
            Text(x+17,bottom+55,205,34,Outputs[i]+"    /    "+Passage.Cost[i]+" 木"+(i==4?"  6 光":""),17,ok?Gold:"99ABA5");
            if (Click(r)) Select(kind);
        }
        Sheet(left+968,bottom,404,104);
        if (Button(left+985,bottom+18,124,66,game.built ? "撤销  Z" : "取消选择")) Cancel();
        if (Button(left+1120,bottom+18,232,66,game.built?"行 舟    Space":chosen != Site.Empty?"请点选地块":"采集并行舟    Space",true)) { Advance(); return; }
        interactive = !gallery;

        if (chart || game.Result != Status.Sailing)
        {
            Box(0,0,width,height,"051820AF");
            float x = mid-360, y = height/2-245;
            Sheet(x,y,720,490);
            string heading = chart ? "海 图  /  选择航线" :
                game.Result==Status.Arrived ? "灯火引航，平安抵达" :
                game.Result==Status.Hungry ? "口粮耗尽" : "未能照亮航道";
            Text(x+38,y+27,640,49,heading,30,Gold,false,true);
            Text(x+38,y+89,660,32,"末昼结算后须点够引航灯，并保留目标灵光。口粮低于零即失败。",18);
            Text(x+38,y+124,660,32,"采集额外得 3 木、3 粮。建筑只计算上下左右的邻居。",18,Pale);
            Text(x+38,y+157,660,32,"滚轮缩放   ·   右拖旋转   ·   Tab 切换远近   ·   右键取消选择",17,Pale);
            for(int i=0; i<3; i++)
            {
                var route = new Passage(i);
                string done = !gallery && PlayerPrefs.HasKey(Key(i)) ? "   已通关" : "";
                string summary = $"{Passage.Routes[i]}     {route.Days} 昼    {route.BeaconGoal} 灯    {route.LightGoal} 光    每昼耗粮 {(i==2?3:2)}";
                if(Button(x+37,y+207+61*i,646,51,summary+done,i==game.route)) { Begin(i); return; }
            }
            Text(x+37,y+405,430,47,"选择航线将重新开局，覆盖当前进度。",17,Gold);
            if (Button(x+481,y+404,202,49,chart?"返回":"再航一次"))
            {
                if(chart) chart=false;
                else Begin(game.route);
            }
        }
    }

    // Replay real turns in a fresh standalone player; never write the player's voyage.
    System.Collections.IEnumerator Gallery()
    {
        Application.runInBackground = true;
        island.Eye.targetTexture = new RenderTexture(Screen.width, Screen.height, 24);
        yield return new WaitForSeconds(1);
        yield return Capture("departure");
        var moves = new[]{Site.Garden,Site.Grove,Site.Shrine,Site.Shrine,Site.Shrine,Site.Beacon,Site.Beacon};
        int[] plots = {5,6,0,10,1,3,9};
        for (int i=0; i<moves.Length; i++)
        {
            Select(moves[i]);
            Place(plots[i]);
            Advance();
            if (i==3)
            {
                island.zoom = 15;
                island.tilt = 49;
                island.orbit = -17;
                Select(Site.Beacon);
                yield return Capture("settlement");
                Cancel();
            }
        }
        island.zoom = 22;
        island.tilt = 31;
        island.orbit = 21;
        yield return Capture("dusk");
        Advance();
        Debug.Log("Gallery ending: " + game.Result);
        Application.Quit(game.Result == Status.Arrived ? 0 : 1);
    }

    System.Collections.IEnumerator Capture(string file)
    {
        yield return new WaitForSeconds(1.25f);
        yield return new WaitForEndOfFrame();
        var previous = RenderTexture.active;
        Canvas.ForceUpdateCanvases();
        island.Eye.Render();
        RenderTexture.active = island.Eye.targetTexture;
        var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        image.Apply();
        RenderTexture.active = previous;
        System.IO.File.WriteAllBytes(file+".png",image.EncodeToPNG());
        Destroy(image);
    }
}
