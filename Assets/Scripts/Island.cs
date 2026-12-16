// SPDX-License-Identifier: Apache-2.0
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Site = Passage.Site;

// Board coordinates stay in the carrier's space, independent of camera orbit and waves.
public sealed class Island
{
    const float Surface = 7.52f, Pitch = 2.14f;
    readonly Transform carrier = new GameObject("玄武").transform;
    readonly Camera eye = new GameObject("Camera").AddComponent<Camera>();
    readonly Light sun = new GameObject("Sun").AddComponent<Light>();
    readonly Material sea = new Material(Resources.Load<Shader>("Sea"));
    readonly Dictionary<string,Material> materials = new Dictionary<string,Material>();
    readonly Renderer[] plots = new Renderer[15];
    readonly GameObject[] buildings = new GameObject[15];
    readonly Site[] shown = new Site[15];
    readonly List<Transform> petals = new List<Transform>();
    readonly string[] assets = {"", "house", "farm", "pagoda", "lighthouse", "command"};
    public float orbit = 14, zoom = 22, tilt = 33;
    public int hover = -1;
    float dusk;
    int newSite = -1;
    float placedTime;
    public Camera Eye => eye;

    static Color Tint(string hex) { ColorUtility.TryParseHtmlString("#"+hex, out var c); return c; }
    Material Paint(string hex, string map = null)
    {
        string key = hex + map;
        if (materials.TryGetValue(key, out var saved)) return saved;
        var mat = new Material(Resources.Load<Material>("Jade"));
        mat.SetColor("_BaseColor", Tint(hex));
        mat.SetFloat("_Smoothness", .14f);
        if (map != null) mat.SetTexture("_BaseMap", Resources.Load<Texture2D>(map + "_albedo"));
        materials.Add(key, mat);
        return mat;
    }

    Renderer Shape(Transform root, PrimitiveType type, Vector3 pos, Vector3 size, string color)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(root, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Paint(color);
        return r;
    }

    GameObject Model(string name, Vector3 pos, float width, float angle = 0)
    {
        var art = Object.Instantiate(Resources.Load<GameObject>(name));
        var rs = art.GetComponentsInChildren<Renderer>();
        var bounds = rs[0].bounds;
        foreach (var r in rs)
        {
            bounds.Encapsulate(r.bounds);
            r.sharedMaterial = Paint("FFFFFF", name);
        }
        var pivot = new GameObject(name);
        art.transform.SetParent(pivot.transform, true);
        art.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        pivot.transform.localScale = Vector3.one * width / Mathf.Max(bounds.size.x, bounds.size.z);
        pivot.transform.localRotation = Quaternion.Euler(0,angle,0);
        pivot.transform.SetParent(carrier, false);
        pivot.transform.localPosition = pos;
        return pivot;
    }

    Vector3 Plot(int i) => new Vector3((i%5-2)*Pitch,Surface,(i/5-1)*Pitch);
    void Tree(Vector3 p, float h, bool cherry)
    {
        Shape(carrier,PrimitiveType.Cylinder,p+Vector3.up*h*.3f,new Vector3(.11f,.36f,.11f)*h,"51392B");
        for (int i=0; i<8; i++)
        {
            var offset = new Vector3(Mathf.Cos(i*2.4f)*.23f,.52f+i*.065f,Mathf.Sin(i*2.4f)*.21f);
            var color = cherry ? (i<4 ? "BB4855":"FF9C90") : (i<4 ? "104739":"288461");
            Shape(carrier,PrimitiveType.Sphere,p+offset*h,new Vector3(.72f,.23f,.46f)*h,color)
                .transform.localRotation = Quaternion.Euler(7,i*70,i%2==0?14:-11);
        }
    }

    public Island()
    {
        eye.gameObject.AddComponent<AudioListener>();
        eye.orthographic = true;
        eye.orthographicSize = 10;
        eye.farClipPlane = 180;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = Tint("67CECE");
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .65f;
        sun.shadowBias = .1f;
        sun.transform.rotation = Quaternion.Euler(48, -37, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        var ocean = Shape(null,PrimitiveType.Plane,new Vector3(0,1.95f,0),Vector3.one*22,"FFFFFF");
        ocean.sharedMaterial = sea;
        var turtle = Model("xuanwu", Vector3.zero, 30);
        turtle.transform.localScale = Vector3.Scale(turtle.transform.localScale,new Vector3(1,.86f,1));
        Shape(carrier,PrimitiveType.Cylinder,new Vector3(0,6.25f,0),new Vector3(13.9f,.74f,10.1f),"3E5243");
        Shape(carrier,PrimitiveType.Cylinder,new Vector3(0,6.94f,0),new Vector3(14.65f,.08f,10.8f),"D49F51");
        Shape(carrier,PrimitiveType.Cylinder,new Vector3(0,7.1f,0),new Vector3(14.8f,.12f,10.9f),"588254");
        Shape(carrier,PrimitiveType.Cube,new Vector3(0,7.28f,0),new Vector3(10.96f,.25f,6.67f),"715032");
        for (int i=0; i<15; i++)
            plots[i] = Shape(carrier, PrimitiveType.Cube, Plot(i)-Vector3.up*.075f,
                new Vector3(2.07f,.15f,2.07f),"DACA94");
        var rng = new System.Random(43);
        for (int i=0; i<45; i++)
        {
            float a = i*2*Mathf.PI/45;
            var p = new Vector3(Mathf.Cos(a)*6.85f,6.95f,Mathf.Sin(a)*5.05f);
            var rock = Shape(carrier,PrimitiveType.Cube,p-Vector3.up*.8f,
                new Vector3(1.1f,1.2f+(float)rng.NextDouble(),.96f),i%3==0?"555B50":"3B5048");
            rock.transform.localRotation = Quaternion.Euler(8+i%4*4,-a*Mathf.Rad2Deg,11+i%5*4);
            float h = .62f+(float)rng.NextDouble()*.58f;
            Shape(carrier,PrimitiveType.Sphere,p,new Vector3(1.3f,h,1.06f),i%3==0?"829846":"3E793F");
            if (i%2==0)
            {
                var vine = new Vector3(p.x*1.073f,6.61f,p.z*1.08f);
                Shape(carrier,PrimitiveType.Sphere,vine,new Vector3(.42f,.96f,.42f),"43734B");
                Shape(carrier,PrimitiveType.Sphere,vine-Vector3.up*.5f,new Vector3(.23f,.59f,.22f),"608339");
            }
            if (i%3==0 && (p.z>0 || Mathf.Abs(p.x)>5.8f)) Tree(p+Vector3.up*.25f,1+h*.64f,i%2==0);
            if (i%4==1)
            {
                Shape(carrier,PrimitiveType.Cylinder,p+Vector3.up*.47f,new Vector3(.1f,.56f,.1f),"603830");
                Shape(carrier,PrimitiveType.Sphere,p+Vector3.up*1.02f,new Vector3(.34f,.43f,.34f),"FF6631");
            }
        }
        for (int i=0; i<52; i++)
        {
            var p = new Vector3((float)rng.NextDouble()*28-14,(float)rng.NextDouble()*5+6,
                (float)rng.NextDouble()*17-8.5f);
            petals.Add(Shape(null,PrimitiveType.Cube,p,new Vector3(.11f,.025f,.073f),"FFCCAB").transform);
        }
    }

    public void Tick(Passage state, bool aiming, float night)
    {
        float t = Time.time;
        dusk = Mathf.Lerp(dusk, night, 1 - Mathf.Exp(-Time.deltaTime*4));
        sun.color = Color.Lerp(Tint("FFF2D4"), Tint("FFAE76"),dusk);
        sun.intensity = 1.25f - dusk*.25f;
        RenderSettings.ambientLight = Color.Lerp(Tint("B4CEDB"),Tint("8491CF"),dusk);
        sea.SetFloat("_Dusk",dusk);
        carrier.localPosition = Vector3.up*(Mathf.Sin(t*.8f)*.089f);
        var direction = Quaternion.Euler(tilt,orbit,0);
        eye.transform.rotation = direction;
        var target = new Vector3(0,Mathf.Lerp(7.8f,5.8f,Mathf.InverseLerp(15,22,zoom)),0);
        // Allow space on the left for the navigation sheet.
        eye.orthographicSize = zoom / Mathf.Min(2.2f,eye.aspect*1.38f);
        eye.transform.position = target - eye.transform.forward*54
            - eye.transform.right*(eye.orthographicSize*eye.aspect*.085f)
            - eye.transform.up*(eye.orthographicSize*.115f);
        hover = -1;
        var ray = eye.ScreenPointToRay(Input.mousePosition);
        var plane = new Plane(Vector3.up,carrier.position+Vector3.up*Surface);
        if (plane.Raycast(ray,out float distance))
        {
            var p = ray.GetPoint(distance);
            int x = Mathf.RoundToInt(p.x/Pitch)+2, z = Mathf.RoundToInt(p.z/Pitch)+1;
            if (x>=0 && x<5 && z>=0 && z<3) hover = x+5*z;
        }
        for (int i=0; i<plots.Length; i++)
        {
            Site s = state.cells[i];
            if (s != shown[i])
            {
                if (buildings[i]) Object.Destroy(buildings[i]);
                if (s != Site.Empty)
                {
                    buildings[i] = Model(assets[(int)s],Plot(i),s==Site.Hall?2.12f:1.86f);
                    if (s == Site.Beacon)
                    {
                        var glow = new GameObject("引航灯火").AddComponent<Light>();
                        glow.transform.SetParent(buildings[i].transform);
                        glow.transform.position = carrier.TransformPoint(Plot(i)+Vector3.up*1.65f);
                        glow.color = Tint("FFAE47");
                        glow.range = 3.8f;
                        glow.intensity = 8;
                        var flame = Shape(glow.transform,PrimitiveType.Sphere,Vector3.zero,
                            Vector3.one*.23f,"FFCD67");
                        flame.transform.localScale /= glow.transform.lossyScale.x;
                        flame.sharedMaterial.EnableKeyword("_EMISSION");
                        flame.sharedMaterial.SetColor("_EmissionColor", Tint("FFCE69")*3);
                    }
                    if (state.built) { newSite = i; placedTime = t; }
                }
                shown[i] = s;
            }
            if (i==newSite && buildings[i])
                buildings[i].transform.localPosition = Plot(i)+Vector3.up*Mathf.Pow(Mathf.Max(0,1-(t-placedTime)*4),2)*1.25f;
            plots[i].sharedMaterial = Paint(s!=Site.Empty ? "AF9565" :
                aiming && hover==i ? "FFF68C" : aiming ? "A7DEAB" : i%2==0 ? "E7D5A7" : "D8C596");
        }

        for (int i=0; i<petals.Count; i++)
        {
            var leaf = petals[i];
            var p = leaf.position;
            p.x += Time.deltaTime*(1.2f+i%5*.18f);
            if (p.x>14) p.x -= 28;
            p.y += Time.deltaTime*Mathf.Cos(t*1.6f+i)*.3f;
            leaf.position = p;
            leaf.Rotate(61*Time.deltaTime,42*Time.deltaTime,90*Time.deltaTime);
        }
    }
}
