using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tipografía propia del juego. Se inspira en los rótulos pintados en el casco de un submarino:
//   - esquinas biseladas, como las formas low-poly
//   - travesaños en forma de ola (A, E, F, H)
//   - cortes de plantilla en la O y la D, y un ojo de buey dentro del 0
// Cada letra son unos pocos trazos sobre una cuadrícula; aquí se les da grosor y se guarda
// el resultado como una fuente .ttf normal, que Unity usa como cualquier otra.
public static class DeepfallFont
{
    const string Folder = "Assets/_Deepfall/Fonts";
    const string Path = Folder + "/Deepfall.ttf";

    const float Cell = 59f;          // una casilla, en unidades de la fuente (1000 = el cuerpo de letra)
    const float HalfStroke = 52f;    // la mitad del grosor del trazo
    const float SideSpace = 47f;     // aire a cada lado de la letra
    const float SmallCaps = 0.78f;   // las minúsculas son mayúsculas más bajas con el mismo trazo
    const float Slant = 24f;         // corte oblicuo al final de los trazos horizontales

    // Una letra es una lista de trazos separados por ';', y un trazo una lista de puntos "x,y".
    // x va de 0 a 7 (algunas letras son más anchas) e y de 0 (línea base) a 10 (altura de la mayúscula).
    // Antes del primer punto puede haber:  ~ ola   = final recto, sin corte oblicuo   @ punto redondo
    static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
    {
        ['A'] = "0,0 0,7 3,10 4,10 7,7 7,0; ~0,4 7,4",
        ['B'] = "0,0 0,10 4.8,10 6.4,8.4 6.4,6.8 4.8,5.2 0,5.2; 4.8,5.2 7,3.4 7,1.8 5.2,0 0,0",
        ['C'] = "7,7.5 7,8 5,10 2,10 0,8 0,2 2,0 5,0 7,2 7,2.5",
        ['D'] = "0,0 0,10; =1.32,10 4.5,10 7,7.5 7,2.5 4.5,0 1.32,0",
        ['E'] = "6.2,10 0,10 0,0 6.2,0; ~0,5 5.6,5",
        ['F'] = "6.2,10 0,10 0,0; ~0,5 5.4,5",
        ['G'] = "7,7.6 7,8 5,10 2,10 0,8 0,2 2,0 5,0 7,2 7,4.6 4,4.6",
        ['H'] = "0,0 0,10; 7,0 7,10; ~0,5 7,5",
        ['I'] = "0,0 0,10",
        ['J'] = "5.5,10 5.5,2 3.5,0 2,0 0,2 0,3",
        ['K'] = "0,0 0,10; 6.1,10 1.6,5 6.4,0; 0,5 1.6,5",
        ['L'] = "0,10 0,0 6,0",
        ['M'] = "0,0 0,10; 0.85,10 4,4.4 7.15,10; 8,10 8,0",
        ['N'] = "0,0 0,10; 0.8,10 6.2,0; 7,0 7,10",
        ['O'] = "=3.15,10 2,10 0,8 0,2 2,0 3.15,0; =3.85,10 5,10 7,8 7,2 5,0 3.85,0",
        ['P'] = "0,0 0,10 5,10 7,8 7,6 5,4 0,4",
        ['Q'] = "2,10 0,8 0,2 2,0 5,0 7,2 7,8 5,10 2,10; 4.4,3 7.6,-0.8",
        ['R'] = "0,0 0,10 5,10 7,8 7,6 5,4 0,4; 3.8,4 7,0",
        ['S'] = "6.8,7.7 6.8,8.2 5,10 1.8,10 0,8.4 0,6.6 1.6,5.2 5.4,4.8 7,3.4 7,1.7 5.2,0 2,0 0.2,1.8 0.2,2.3",
        ['T'] = "0,10 7,10; 3.5,10 3.5,0",
        ['U'] = "0,10 0,2 2,0 5,0 7,2 7,10",
        ['V'] = "0,10 3.5,0; 3.5,0 7,10",
        ['W'] = "0,10 2.3,0; 2.3,0 4.75,8 7.2,0; 7.2,0 9.5,10",
        ['X'] = "0,0 7,10; 0,10 7,0",
        ['Y'] = "0,10 3.5,5 7,10; 3.5,5 3.5,0",
        ['Z'] = "0,10 7,10; 7,10 0,0; 0,0 7,0",

        ['0'] = "2,10 0,8 0,2 2,0 4,0 6,2 6,8 4,10 2,10; @3,5",
        ['1'] = "2.6,0 2.6,10; 1.4,10 0,8.7",
        ['2'] = "0,7.6 0,8 2,10 4,10 6,8 6,6.2 0,0; 0,0 6,0",
        ['3'] = "0,8 2,10 4,10 6,8 6,6.7 4.5,5.2 2,5.2; 4.5,5.2 6,3.7 6,2 4,0 2,0 0,2",
        ['4'] = "4.6,0 4.6,10; 3.9,10 0,3 6.6,3",
        ['5'] = "5.8,10 0.3,10 0.3,5.8 4,5.8 6,4 6,2 4,0 2,0 0,1.8",
        ['6'] = "5.8,8.4 4.2,10 2,10 0,8 0,2 2,0 4,0 6,2 6,3.8 4,5.8 0,5.8",
        ['7'] = "0,10 6,10; 6,10 2,0",
        ['8'] = "2,5.2 0.4,6.8 0.4,8.4 2,10 4,10 5.6,8.4 5.6,6.8 4,5.2 2,5.2; 2,5.2 0,3.4 0,1.8 2,0 4,0 6,1.8 6,3.4 4,5.2",
        ['9'] = "0.2,1.6 1.8,0 4,0 6,2 6,8 4,10 2,10 0,8 0,6.2 2,4.2 6,4.2",

        ['.'] = "@0.3,0.1",
        [','] = "0.7,0.5 0,-1.5",
        [':'] = "@0.3,1.6; @0.3,6.2",
        ['·'] = "@0.3,4.6",
        ['!'] = "0,10 0,3.6; @0,0.1",
        ['¡'] = "0,0 0,6.4; @0,9.9",
        ['?'] = "0,7.8 0,8 2,10 4,10 6,8 6,6.6 3,4.8 3,3.4; @3,0.1",
        ['¿'] = "6,2.2 6,2 4,0 2,0 0,2 0,3.4 3,5.2 3,6.6; @3,9.9",
        ['-'] = "0,4.6 4,4.6",
        ['–'] = "0,4.6 6,4.6",
        ['+'] = "=0,4.6 5.6,4.6; 2.8,1.8 2.8,7.4",
        ['/'] = "0,-0.6 4.4,10.6",
        ['('] = "2,11 0,9 0,1 2,-1",
        [')'] = "0,11 2,9 2,1 0,-1",
        ['\''] = "0,10 0,7.4",
        ['"'] = "0,10 0,7.4; 2.6,10 2.6,7.4",
        ['×'] = "0,2 5,7; 0,7 5,2",
    };

    // Letras con acento: la letra base y la forma del acento. 'c' es el centro de la letra.
    static readonly (string letters, string bases, string accent)[] Accents =
    {
        ("ÁÉÍÓÚ", "AEIOU", "acute"), ("ÀÈÒ", "AEO", "grave"), ("ÏÜ", "IU", "dots"), ("Ñ", "N", "tilde"), ("Ç", "C", "cedilla"),
    };

    public static Font Load()
    {
        if (!File.Exists(Path))
        {
            GameBaseBuilder.EnsureFolder("Assets/_Deepfall", "Fonts");
            File.WriteAllBytes(Path, TrueTypeWriter.Write("Deepfall", BuildGlyphs()));
            AssetDatabase.ImportAsset(Path);
        }
        return AssetDatabase.LoadAssetAtPath<Font>(Path);
    }

    static List<Glyph> BuildGlyphs()
    {
        var glyphs = new List<Glyph> { new Glyph { character = ' ', advance = 290 }, new Glyph { character = '\u00A0', advance = 290 } };
        foreach (var pair in Strokes) Add(glyphs, pair.Key, pair.Value);
        foreach (var (letters, bases, accent) in Accents)
            for (int i = 0; i < letters.Length; i++)
            {
                string strokes = Strokes[bases[i]];
                Add(glyphs, letters[i], strokes + "; " + Accent(accent, Width(strokes) * 0.5f));
            }
        return glyphs;
    }

    static void Add(List<Glyph> glyphs, char character, string strokes)
    {
        glyphs.Add(Build(character, strokes, 1f));
        if (char.IsLetter(character)) glyphs.Add(Build(char.ToLowerInvariant(character), strokes, SmallCaps));
    }

    static string Accent(string name, float c)
    {
        string At(float x, float y) => (c + x).ToString(CultureInfo.InvariantCulture) + "," + y.ToString(CultureInfo.InvariantCulture);
        switch (name)
        {
            case "acute": return At(-0.9f, 12f) + " " + At(1.4f, 13.9f);
            case "grave": return At(0.9f, 12f) + " " + At(-1.4f, 13.9f);
            case "dots": return "@" + At(-1.5f, 12.8f) + "; @" + At(1.5f, 12.8f);
            case "tilde": return "~" + At(-2.2f, 12.9f) + " " + At(2.2f, 12.9f);
            default: return At(0.6f, 0f) + " " + At(-0.4f, -2.4f); // cedilla
        }
    }

    // ==================== de trazos a contornos ====================

    static Glyph Build(char character, string strokes, float scale)
    {
        var glyph = new Glyph { character = character };
        foreach (string stroke in strokes.Split(';')) AddStroke(glyph, stroke.Trim(), scale);
        glyph.advance = Mathf.RoundToInt(Width(strokes) * Cell * scale + 2f * (HalfStroke + SideSpace));
        return glyph;
    }

    // Los acentos no cuentan para el ancho: no son más anchos que su letra.
    static float Width(string strokes)
    {
        float max = 0f;
        foreach (string stroke in strokes.Split(';'))
            foreach (Vector2 point in Parse(stroke.Trim())) max = Mathf.Max(max, point.x);
        return max;
    }

    static List<Vector2> Parse(string stroke)
    {
        var points = new List<Vector2>();
        foreach (string pair in stroke.TrimStart('~', '=', '@').Split(' '))
        {
            string[] xy = pair.Split(',');
            points.Add(new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture)));
        }
        return points;
    }

    static void AddStroke(Glyph glyph, string stroke, float scale)
    {
        char kind = stroke[0];
        var cells = Parse(stroke);
        if (kind == '~') cells = Wave(cells[0], cells[1]);

        var points = new List<Vector2>();
        foreach (Vector2 cell in cells)
            points.Add(cell * (Cell * scale) + new Vector2(SideSpace + HalfStroke, HalfStroke));

        if (kind == '@')
        {
            glyph.AddContour(Octagon(points[0], HalfStroke * 1.25f));
            return;
        }

        // Cada tramo es un rectángulo y en cada esquina se añade la cuña que falta por fuera.
        // Las piezas se solapan, pero al girar todas en el mismo sentido se ven como una sola.
        int last = points.Count - 1;
        bool closed = points[0] == points[last];
        for (int i = 0; i < last; i++)
        {
            Vector2 a = points[i], b = points[i + 1];
            Vector2 along = (b - a).normalized, side = new Vector2(-along.y, along.x) * HalfStroke;
            float startCut = i == 0 && !closed ? Cut(kind, along, a) : 0f;
            float endCut = i == last - 1 && !closed ? Cut(kind, along, b) : 0f;
            var piece = new[]
            {
                a + side - along * (side.y > 0f ? startCut : -startCut), b + side + along * (side.y > 0f ? endCut : -endCut),
                b - side + along * (side.y > 0f ? -endCut : endCut), a - side - along * (side.y > 0f ? -startCut : startCut),
            };
            if (kind != '=' && !closed)
            {
                if (i == 0) Trim(piece, 0, 3, along, cells[0].y, scale);
                if (i == last - 1) Trim(piece, 1, 2, along, cells[last].y, scale);
            }
            glyph.AddContour(piece);
            if (i < last - 1) AddCorner(glyph, a, b, points[i + 2]);
            else if (closed) AddCorner(glyph, a, b, points[1]);
        }
    }

    // Cuánto sobresale el lado de arriba en el extremo de un trazo horizontal. En la mitad baja
    // de la letra es al revés: sobresale el de abajo. Así E, F, L o T acaban como una aleta.
    static float Cut(char kind, Vector2 along, Vector2 end)
    {
        if (kind == '=' || Mathf.Abs(along.y) > 0.01f) return 0f;
        return end.y > HalfStroke + 5f * Cell * SmallCaps ? Slant : end.y < HalfStroke + 1f ? -Slant : 0f;
    }

    // Un trazo inclinado o vertical que acaba arriba o abajo del todo se corta en horizontal, justo en
    // la línea: así todas las letras se apoyan a la misma altura.
    static void Trim(Vector2[] piece, int left, int right, Vector2 along, float cellY, float scale)
    {
        if (Mathf.Abs(along.y) < 0.01f || (cellY != 0f && cellY != 10f)) return;
        float y = cellY == 0f ? 0f : 10f * Cell * scale + 2f * HalfStroke;
        foreach (int i in new[] { left, right }) piece[i] += along * ((y - piece[i].y) / along.y);
    }

    static List<Vector2> Wave(Vector2 from, Vector2 to)
    {
        const int steps = 10;
        var points = new List<Vector2>();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            points.Add(Vector2.Lerp(from, to, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI * 2f) * 0.75f));
        }
        return points;
    }

    static void AddCorner(Glyph glyph, Vector2 a, Vector2 corner, Vector2 b)
    {
        Vector2 u = (corner - a).normalized, v = (b - corner).normalized;
        float turn = u.x * v.y - u.y * v.x; // > 0 gira a la izquierda: el hueco queda a la derecha
        if (Mathf.Abs(turn) < 0.001f) return;
        float sign = turn > 0f ? -1f : 1f;
        Vector2 n1 = new Vector2(-u.y, u.x) * (sign * HalfStroke), n2 = new Vector2(-v.y, v.x) * (sign * HalfStroke);
        Vector2 middle = (n1 + n2).normalized;
        // La punta exacta puede ser larguísima en un ángulo muy cerrado (la M, la V): se recorta
        float length = Mathf.Min(HalfStroke / Mathf.Max(0.1f, Vector2.Dot(middle, n1.normalized)), HalfStroke * 1.42f);
        glyph.AddContour(new[] { corner, corner + n1, corner + middle * length, corner + n2 });
    }

    static Vector2[] Octagon(Vector2 center, float radius)
    {
        var points = new Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            float angle = (i + 0.5f) * Mathf.PI / 4f;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        return points;
    }
}

// Una letra ya dibujada: contornos cerrados, en unidades de la fuente.
public class Glyph
{
    public char character;
    public int advance; // cuánto avanza el texto después de esta letra
    public readonly List<Vector2Int[]> contours = new List<Vector2Int[]>();

    public void AddContour(Vector2[] points)
    {
        float area = 0f;
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % points.Length];
            area += a.x * b.y - b.x * a.y;
        }
        // En TrueType lo que está relleno gira en sentido horario
        if (area > 0f) System.Array.Reverse(points);
        contours.Add(System.Array.ConvertAll(points, Vector2Int.RoundToInt));
    }
}
