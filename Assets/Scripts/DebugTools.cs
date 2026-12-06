using UnityEngine;

public class DebugTools : MonoBehaviour
{
    [Tooltip("Оставь выключенным для финального билда")]
    public bool allowInRelease = false;
    public bool showHelp = true;

    bool godMode;
    int speedIndex;
    readonly float[] speeds = { 1f, 2f, 4f };

    bool Allowed => Application.isEditor || Debug.isDebugBuild || allowInRelease;

    void Update()
    {
        if (!Allowed) return;
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (Input.GetKeyDown(KeyCode.F1)) showHelp = !showHelp;

        if (Input.GetKeyDown(KeyCode.F2))
        {
            godMode = !godMode;
            gm.debugInvincible = godMode;
        }

        if (Input.GetKeyDown(KeyCode.F3)) gm.DebugAddDistance(300f);

        if (Input.GetKeyDown(KeyCode.F4)) gm.DebugAddMoney(500);

        if (Input.GetKeyDown(KeyCode.F5)) gm.DebugSetDistance(gm.routeLength - 60f);

        if (Input.GetKeyDown(KeyCode.F6)) gm.DebugForceFinish();

        if (Input.GetKeyDown(KeyCode.F7)) gm.DebugForceCrash();

        if (Input.GetKeyDown(KeyCode.F8))
            speedIndex = (speedIndex + 1) % speeds.Length;

        if (Input.GetKeyDown(KeyCode.F9)) gm.DebugSetTimeLeft(10f);

        float mul = speeds[speedIndex];
        if (Time.timeScale > 0.99f && Mathf.Abs(Time.timeScale - mul) > 0.01f)
            Time.timeScale = mul;
    }

    void OnGUI()
    {
        if (!Allowed || !showHelp) return;
        var gm = GameManager.Instance;

        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 14,
            richText = true
        };
        style.normal.textColor = Color.white;

        string text =
            "<b>DEBUG</b>  (F1 — скрыть)\n" +
            "F2  бессмертие: " + (godMode ? "<color=lime>ВКЛ</color>" : "выкл") + "\n" +
            "F3  вперёд +300\n" +
            "F4  деньги +500\n" +
            "F5  почти финиш\n" +
            "F6  победа сразу\n" +
            "F7  авария с ДПС\n" +
            "F8  время x" + speeds[speedIndex] + "\n" +
            "F9  осталось 10 с";

        if (gm != null)
            text += "\n\n" + gm.State +
                    "\nпуть " + Mathf.RoundToInt(gm.Distance) + "/" + Mathf.RoundToInt(gm.routeLength) +
                    "\nденьги " + gm.Money;

        GUI.Box(new Rect(10, 10, 230, 250), text, style);
    }
}
