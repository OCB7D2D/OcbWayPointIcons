using UnityEngine;

public class XUiC_CustomWayPointIcons : XUiController
{

    public static string ID = "";

    private const int CellSize = 43;

    private static int rows = 1;
    private static int cols = 1;
    private static int count = 0;

    private static string rowsText = "1";
    private static string colsText = "1";
    private static string outerHeightText = "49";
    private static string outerWidthText = "49";
    private static string innerHeightText = "43";
    private static string innerWidthText = "43";

    public static int Rows => rows;
    public static int Cols => cols;

    public static int Count => count;

    public static void SetIconCount(int iconCount)
    {
        count = iconCount;
        if (iconCount <= 0)
        {
            Log.Warning("[OcbWayPointIcons] Waypoint icon list is empty");
            rows = cols = 1;
        }
        else
        {
            cols = (int)Mathf.Ceil(Mathf.Sqrt(.66f * iconCount));
            rows = (int)Mathf.Ceil(iconCount / (float)cols);
        }

        rowsText = rows.ToString();
        colsText = cols.ToString();
        outerHeightText = (rows * CellSize + 6).ToString();
        outerWidthText = (cols * CellSize + 6).ToString();
        innerHeightText = (rows * CellSize).ToString();
        innerWidthText = (cols * CellSize).ToString();
    }

    public override void Init()
    {
        ID = WindowGroup.Id;
        base.Init();
        IsDirty = true;
    }

    public override void OnOpen()
    {
        base.OnOpen();
        IsDirty = true;
    }

    public override void Update(float _dt)
    {
        base.Update(_dt);
        if (!XUi.IsGameRunning()) return;
        if (IsDirty == false) return;
        RefreshBindings();
        IsDirty = false;
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "rows":
                value = rowsText;
                return true;
            case "cols":
                value = colsText;
                return true;
            case "outerHeight":
                value = outerHeightText;
                return true;
            case "outerWidth":
                value = outerWidthText;
                return true;
            case "innerHeight":
                value = innerHeightText;
                return true;
            case "innerWidth":
                value = innerWidthText;
                return true;
            case "cellHeight":
                value = "43";
                return true;
            case "cellWidth":
                value = "43";
                return true;
        }
        value = "";
        return false;
    }

}
