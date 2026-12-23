using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DistrictNavigator : MaskableGraphic
{
    const float Width = 308, Height = 228, Scale = 1.32f;
    static readonly Color32 Ink = new(32, 27, 24, 255);
    static readonly Color32 Gold = new(255, 200, 74, 255);
    readonly List<Vector2> path = new();
    GameManager game;
    TrafficNetwork streets;
    Canvas overlay;
    DistrictMapLayer map;
    Text caption;
    Vector2 player, target, shop, metro;
    float heading, nextRoute;
    bool delivering, underground;

    public static DistrictNavigator Create(GameManager game, BaseDistrict district, TrafficNetwork streets)
    {
        var root = new GameObject("NavigatorCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var frame = Child<UnityEngine.UI.Image>(root.transform, "BrassFrame", Width+8, Height+44);
        frame.color = UITheme.AccentGold;
        var rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
        rect.anchoredPosition = new Vector2(-24, 24);
        Child<UnityEngine.UI.Image>(rect, "Backing", Width+4, Height+40).color = Ink;
        var view = Child<UnityEngine.UI.Image>(rect, "Viewport", Width, Height);
        view.rectTransform.anchoredPosition = Vector2.up * 18;
        view.color = new Color32(62, 54, 46, 255);
        view.gameObject.AddComponent<RectMask2D>();
        var map = Child<DistrictMapLayer>(view.transform, "StreetPlan", 8000, 8000);
        map.district = district;
        map.rectTransform.localScale = Vector3.one * Scale;
        var nav = Child<DistrictNavigator>(view.transform, "Directions", Width, Height);
        nav.game = game;
        nav.streets = streets;
        nav.map = map;
        nav.overlay = canvas;
        foreach (var f in district.footprints)
        {
            if (f.title == "SPAR") nav.shop = XZ(f.center);
            if (f.title == "Metro") nav.metro = XZ(f.center);
        }
        var label = Child<Text>(rect, "Distance", Width, 36);
        label.rectTransform.anchoredPosition = Vector2.down * (Height * .5f);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 21;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = UITheme.TextLight;
        nav.caption = label;
        canvas.enabled = false;
        return nav;
    }

    static T Child<T>(Transform parent, string name, float width, float height) where T : Graphic
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
        item.rectTransform.SetParent(parent, false);
        item.rectTransform.sizeDelta = new Vector2(width, height);
        item.raycastTarget = false;
        return item;
    }

    public void SetRoutes(SingleRouteData[] routes)
    {
        map.routes = routes;
        map.SetVerticesDirty();
        nextRoute = 0;
    }

    static Vector2 XZ(Vector3 p) => new(p.x, p.z);
    Vector2 ScreenPoint(Vector2 world) => (world - player) * Scale;

    void LateUpdate()
    {
        overlay.enabled = game != null && game.playerController != null && !game.IsInMenu() &&
            !game.IsDayEnded() && GameManager.ActiveDialogOwner == null;
        if (!overlay.enabled) return;
        var rider = game.playerController.transform;
        var order = game.NavigationTarget;
        Vector2 position = XZ(rider.position);
        bool below = rider.position.y < MetroStation.Platform.y + 7;
        Vector2 goal = below ? XZ(MetroStation.Platform) : order != null ? XZ(order.position) : shop;
        bool changed = delivering != (order != null) || target != goal || underground != below;
        bool moved = position != player;
        if (!changed && !moved && heading == rider.eulerAngles.y && nextRoute > Time.time) return;
        player = position;
        heading = rider.eulerAngles.y;
        target = goal;
        delivering = order != null;
        underground = below;
        map.rectTransform.anchoredPosition = -player * Scale;
        if (changed || Time.time >= nextRoute)
        {
            nextRoute = Time.time + .2f;
            path.Clear();
            float distance = Vector2.Distance(player, target);
            if (underground) { path.Add(player); path.Add(target); }
            else if (distance > 18) streets?.Directions(player, target, path);
            if (path.Count > 1)
            {
                distance = 0;
                for (int i = 1; i < path.Count; i++) distance += Vector2.Distance(path[i-1], path[i]);
            }
            string destination = delivering ? UITheme.Tr("ДОСТАВКА", "DELIVERY") : "SPAR";
            if (underground) destination = UITheme.Tr("ВЫХОД", "EXIT");
            caption.text = destination + "   •   " + Mathf.RoundToInt(distance) + UITheme.Tr(" м", " m");
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, color, Vector2.zero);
            vh.AddVert(b, color, Vector2.zero);
            vh.AddVert(c, color, Vector2.zero);
            vh.AddTriangle(i, i+1, i+2);
        }
        void Line(Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 v = Vector2.Perpendicular((b-a).normalized) * (width * .5f);
            Triangle(a+v, b+v, b-v, color);
            Triangle(a+v, b-v, a-v, color);
        }
        void Disc(Vector2 p, float r, Color32 color)
        {
            Vector2 prev = Vector2.right * r;
            for (int i = 1; i <= 24; i++)
            {
                float a = i * Mathf.PI / 12;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Triangle(p, p+v, p+prev, color);
                prev = v;
            }
        }
        void Arrow(Vector2 p, Vector2 dir, float r, Color32 color)
        {
            Vector2 side = Vector2.Perpendicular(dir) * (.72f * r);
            var tail = p - dir * r * .8f;
            Triangle(p+dir*r, tail-side, p-dir*r*.38f, color);
            Triangle(p+dir*r, p-dir*r*.38f, tail+side, color);
        }
        for (int pass = 0; pass < 2; pass++)
        for (int i = 1; i < path.Count; i++)
            Line(ScreenPoint(path[i-1]), ScreenPoint(path[i]), pass == 0 ? 8 : 4, pass == 0 ? Ink : Gold);

        var m = ScreenPoint(metro);
        Disc(m, 13, Ink);
        Disc(m, 11, new Color32(211, 51, 41, 255));
        for (int side = -1; side <= 1; side += 2)
        {
            var top = m + new Vector2(side*4, 5);
            Line(m + new Vector2(side*6, -5), top, 3, Color.white);
            Line(top, m + Vector2.down * 3, 3, Color.white);
        }
        Vector2 s = ScreenPoint(shop);
        Disc(s, 10, Ink);
        Disc(s, 8, new Color32(40, 151, 91, 255));
        Triangle(s+Vector2.up*6, s+new Vector2(5,-3), s+new Vector2(-5,-3), Color.white);
        Line(s, s-Vector2.up*6, 2, Color.white);

        Vector2 end = ScreenPoint(target);
        float extent = Mathf.Max(Mathf.Abs(end.x)/(Width/2-14), Mathf.Abs(end.y)/(Height/2-14));
        if (extent > 1)
        {
            Arrow(end/extent, end.normalized, 14, Ink);
            Arrow(end/extent, end.normalized, 10, Gold);
        }
        else if (delivering || underground)
        {
            Disc(end, 11, Ink);
            Disc(end, 9, Gold);
            Disc(end, 4, Ink);
        }
        Vector2 forward = XZ(Quaternion.Euler(0,heading,0) * Vector3.forward);
        Arrow(Vector2.zero, forward, 17, Ink);
        Arrow(Vector2.zero, forward, 13, Color.white);
        Arrow(Vector2.zero, forward, 10, new Color32(34, 178, 232, 255));
    }
}
