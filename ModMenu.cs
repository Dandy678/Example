using System;
using System.Reflection;
using UnityEngine;

public class ModMenu : MonoBehaviour
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    bool open, stamina, speed, freeze, hide, noGuilt, soda, hidden;
    float walk, run;
    PlayerScript player;
    GameControllerScript gc;

    static object Get(object o, string n)
    {
        if (o == null) return null;
        FieldInfo f = o.GetType().GetField(n, F);
        return f == null ? null : f.GetValue(o);
    }

    static void Set(object o, string n, object v)
    {
        if (o == null || v == null) return;
        FieldInfo f = o.GetType().GetField(n, F);
        if (f != null) f.SetValue(o, Convert.ChangeType(v, f.FieldType));
    }

    static void Call(object o, string n, params object[] args)
    {
        if (o == null) return;
        MethodInfo m = o.GetType().GetMethod(n, F);
        if (m != null) m.Invoke(o, args);
    }

    static bool Flag(object o, string n)
    {
        object v = Get(o, n);
        return v is bool && (bool)v;
    }

    void OpenExits()
    {
        if (gc == null || !Flag(gc, "spoopMode") || Flag(gc, "finaleMode")) return;
        Set(gc, "notebooks", 12);
        Call(gc, "UpdateNotebookCount");
        if (!Flag(gc, "finaleMode")) Call(gc, "ActivateFinaleMode");
    }

    void LateUpdate()
    {
        if (player == null)
        {
            player = FindObjectOfType<PlayerScript>();
            if (player != null)
            {
                walk = Convert.ToSingle(Get(player, "walkSpeed"));
                run = Convert.ToSingle(Get(player, "runSpeed"));
            }
        }
        if (gc == null) gc = FindObjectOfType<GameControllerScript>();

        if (stamina) Set(player, "stamina", Get(player, "maxStamina"));
        if (noGuilt) Set(player, "guilt", 0f);
        if (speed) { Set(player, "walkSpeed", walk * 2f); Set(player, "runSpeed", run * 2f); }

        if (soda && gc != null)
        {
            int[] items = Get(gc, "item") as int[];
            if (items != null && Array.IndexOf(items, 4) < 0) Call(gc, "CollectItem", 4);
        }

        GameObject baldi = Get(gc, "baldi") as GameObject;
        if (baldi == null) return;
        if (hide && baldi.activeSelf) { baldi.SetActive(false); hidden = true; }
        if (!hide && hidden) { baldi.SetActive(true); hidden = false; }
        if (freeze) Stop(true);
    }

    void Stop(bool value)
    {
        object agent = Get(Get(gc, "baldiScrpt"), "agent");
        if (agent == null) return;
        PropertyInfo p = agent.GetType().GetProperty("isStopped");
        Behaviour b = agent as Behaviour;
        if (p != null && b != null && b.isActiveAndEnabled) p.SetValue(agent, value, null);
    }

    void OnGUI()
    {
        float s = Mathf.Max(1f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        GUI.depth = -1000;
        if (GUI.Button(new Rect(10, 10, 90, 40), "MOD")) open = !open;
        if (!open) return;

        GUILayout.BeginArea(new Rect(10, 55, 240, 520), GUI.skin.box);
        stamina = Toggle(stamina, "Infinite stamina");

        bool was = speed;
        speed = Toggle(speed, "2x speed");
        if (was && !speed) { Set(player, "walkSpeed", walk); Set(player, "runSpeed", run); }

        was = freeze;
        freeze = Toggle(freeze, "Freeze Baldi");
        if (was && !freeze) Stop(false);

        hide = Toggle(hide, "Remove Baldi");
        noGuilt = Toggle(noGuilt, "No rule breaking");

        soda = Toggle(soda, "Infinite BSODA");
        if (GUILayout.Button("12 notebooks + exits", GUILayout.Height(40))) OpenExits();

        if (GUILayout.Button("Unlock all doors", GUILayout.Height(40)))
            foreach (DoorScript d in FindObjectsOfType<DoorScript>())
                d.SendMessage("UnlockDoor", SendMessageOptions.DontRequireReceiver);
        GUILayout.EndArea();
    }

    static bool Toggle(bool v, string label)
    {
        if (GUILayout.Button(label + (v ? ": ON" : ": OFF"), GUILayout.Height(40))) v = !v;
        return v;
    }
}
