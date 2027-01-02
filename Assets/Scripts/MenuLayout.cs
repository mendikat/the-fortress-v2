using UnityEngine;

/// <summary>Dónde está cada cosa en los menús, en puntos de la pantalla y desde arriba. Lo usan el dibujo y el ratón.</summary>
public sealed partial class Game
{
    /// <summary>La medida de todo: una centésima del alto, o menos si la pantalla es estrecha. Siempre caben 161 de ancho y 100 de alto.</summary>
    public static float U => Mathf.Min(Screen.height, Screen.width * 0.62f) / 100;
    public static float Wide => Screen.width / U;
    public static float Tall => Screen.height / U;
    public static float NavX => Mathf.Max(9, (Wide - 190) / 3);
    public static float NavY => (Tall - 100) / 2;

    static Rect Units(float x, float y, float w, float h) => new Rect(x * U, y * U, w * U, h * U);

    /// <summary>La lista de la izquierda: la del menú principal o la de la pausa, que sigue a la vista al abrir una opción.</summary>
    public Page NavPage =>
        Menu == Page.Main || Menu == Page.Pause ? Menu
        : back.Count > 0 ? back.Peek().page
        : Page.Main;
    public int NavSel =>
        Menu == NavPage ? Sel
        : back.Count > 0 ? back.Peek().sel
        : 1; // con la C se entra a cargar sin pasar por el menú

    public Rect NavRow(int i) => Units(NavX, NavY + 35 + i * 6.5f, 56, 6.5f);

    /// <summary>El panel de la derecha.</summary>
    public Rect Pane => Units(NavX + 64, NavY + 9, Mathf.Min(Wide - 2 * NavX - 64, 108), 78);

    /// <summary>El hueco del mapa y el panel que lleva al lado.</summary>
    public Rect MapPane => Units(6, 6, Wide - 60, Tall - 18);
    public Rect MapSide => Units(Wide - 51, 6, 45, Tall - 18);

    /// <summary>El recuadro de cada opción.</summary>
    public Rect Row(int i)
    {
        if (Menu == NavPage)
            return NavRow(i);
        var p = Pane;
        float u = U;
        Rect In(float y, float h) => new Rect(p.x + 5 * u, p.y + y * u, p.width - 10 * u, h * u);
        var last = new Rect(p.x + 5 * u, p.yMax - 10.5f * u, 30 * u, 6.5f * u); // VOLVER
        switch (Menu)
        {
            case Page.Volume:
                return i < 2 ? In(15 + i * 17, 15) : last;
            case Page.Controls:
                return i == 0 ? In(14.5f, 14)
                    : i == 1 ? In(30, 8)
                    : last;
            case Page.Records:
                return last;
            case Page.Map:
                var s = MapSide;
                return new Rect(s.x + 3 * u, s.yMax - (3 + (MenuItems.Length - i) * 6.8f) * u, s.width - 6 * u, 6.2f * u);
            default:
                return In(14 + i * 12, 11);
        }
    }

    /// <summary>La barra de un volumen o de la sensibilidad, de la primera marca a la última.</summary>
    public Rect Bar(int i)
    {
        var r = Row(i);
        float u = U;
        return new Rect(r.x + 4 * u, r.y + 7 * u, r.width - 8 * u, 5 * u);
    }

    /// <summary>Las dos mitades del selector de teclas.</summary>
    public Rect KeySet(bool classic)
    {
        var r = Row(1);
        float w = 21 * U;
        return new Rect(r.xMax - (classic ? 1 : 2) * w - U, r.y + U, w, r.height - 2 * U);
    }

    bool OnBar => (Menu == Page.Controls && Sel == 0) || (Menu == Page.Volume && Sel < 2);
}
