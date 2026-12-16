using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// Escribe una fuente TrueType (.ttf) a partir de los contornos de sus letras.
// Un .ttf es un índice seguido de varias tablas: qué letra es cada dibujo (cmap), los dibujos (glyf),
// dónde empieza cada uno (loca), cuánto avanza el texto (hmtx), medidas generales (head, hhea, OS/2)...
// Formato: https://learn.microsoft.com/typography/opentype/spec/
public static class TrueTypeWriter
{
    const int UnitsPerEm = 1000, Ascent = 930, Descent = -230;

    // Los números van con el byte más alto primero, al revés que en un PC.
    class Table
    {
        public readonly MemoryStream data = new MemoryStream();
        public Table U8(int v) { data.WriteByte((byte)v); return this; }
        public Table U16(params int[] values) { foreach (int v in values) { U8(v >> 8); U8(v); } return this; }
        public Table U32(params long[] values) { foreach (long v in values) { U16((int)(v >> 16) & 0xFFFF, (int)v & 0xFFFF); } return this; }
        public Table Bytes(byte[] v) { data.Write(v, 0, v.Length); return this; }
        public byte[] Padded() { while (data.Length % 4 != 0) U8(0); return data.ToArray(); }
    }

    public static byte[] Write(string name, List<Glyph> source)
    {
        // El dibujo 0 es obligatorio: es el que sale cuando falta una letra
        var missing = new Glyph { advance = 500 };
        missing.AddContour(new[] { new Vector2(60, 0), new Vector2(60, 700), new Vector2(440, 700), new Vector2(440, 0) });
        source = source.OrderBy(g => g.character).ToList();
        var glyphs = new List<Glyph> { missing };
        glyphs.AddRange(source);

        var glyf = new Table();
        var loca = new Table();
        var hmtx = new Table();
        int maxPoints = 0, maxContours = 0;
        foreach (var glyph in glyphs)
        {
            loca.U32(glyf.data.Length);
            int left = 0;
            if (glyph.contours.Count > 0)
            {
                var points = glyph.contours.SelectMany(c => c).ToArray();
                left = points.Min(p => p.x);
                maxPoints = Math.Max(maxPoints, points.Length);
                maxContours = Math.Max(maxContours, glyph.contours.Count);

                glyf.U16(glyph.contours.Count, left, points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
                int end = -1;
                foreach (var contour in glyph.contours) glyf.U16(end += contour.Length);
                glyf.U16(0); // sin instrucciones de ajuste a la pantalla
                foreach (var _ in points) glyf.U8(1); // todos los puntos son esquinas, no hay curvas
                // De cada punto se guarda la diferencia con el anterior: primero todas las X, luego las Y
                int previous = 0;
                foreach (var p in points) { glyf.U16(p.x - previous); previous = p.x; }
                previous = 0;
                foreach (var p in points) { glyf.U16(p.y - previous); previous = p.y; }
                while (glyf.data.Length % 4 != 0) glyf.U8(0);
            }
            hmtx.U16(glyph.advance, left);
        }
        loca.U32(glyf.data.Length);

        var tables = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["glyf"] = glyf.Padded(),
            ["loca"] = loca.Padded(),
            ["hmtx"] = hmtx.Padded(),
            ["cmap"] = CharacterMap(source),
            ["head"] = new Table().U32(0x00010000, 0x00010000, 0, 0x5F0F3CF5).U16(3, UnitsPerEm).U32(0, 0, 0, 0)
                .U16(0, Descent, UnitsPerEm, Ascent, 0, 8, 2, 1, 0).Padded(),
            ["hhea"] = new Table().U32(0x00010000).U16(Ascent, Descent, 0, glyphs.Max(g => g.advance), 0, 0, UnitsPerEm, 1)
                .U16(0, 0, 0, 0, 0, 0, 0, glyphs.Count).Padded(),
            ["maxp"] = new Table().U32(0x00010000).U16(glyphs.Count, maxPoints, maxContours, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0).Padded(),
            ["name"] = Names(name),
            ["post"] = new Table().U32(0x00030000, 0).U16(-100, 50).U32(0, 0, 0, 0, 0).Padded(),
            ["OS/2"] = new Table().U16(3, 560, 700, 5, 0, 650, 600, 0, 75, 650, 600, 0, 350, 50, 250, 0)
                .Bytes(new byte[10]).U32(3, 0, 0, 0).Bytes(Encoding.ASCII.GetBytes("DEEP"))
                .U16(0x40, source.First().character, source.Last().character, Ascent, Descent, 0, Ascent, -Descent)
                .U32(1, 0).U16(546, 700, 0, 32, 1).Padded(),
        };
        return Assemble(tables);
    }

    // Cada letra es un tramo de un solo carácter: no es lo más compacto, pero sí lo más simple.
    static byte[] CharacterMap(List<Glyph> glyphs)
    {
        int segments = glyphs.Count + 1; // el último tramo, 0xFFFF, es obligatorio
        int power = 1, log = 0;
        while (power * 2 <= segments) { power *= 2; log++; }

        var codes = glyphs.Select(g => (int)g.character).ToArray();
        var table = new Table().U16(0, 1, 3, 1).U32(12)
            .U16(4, 16 + segments * 8, 0, segments * 2, power * 2, log, segments * 2 - power * 2);
        table.U16(codes).U16(0xFFFF, 0);                                    // final de cada tramo
        table.U16(codes).U16(0xFFFF);                                       // principio
        table.U16(codes.Select((code, i) => i + 1 - code).ToArray()).U16(1); // número de dibujo - código
        table.U16(new int[segments]);
        return table.Padded();
    }

    static byte[] Names(string name)
    {
        var entries = new[] { (1, name), (2, "Regular"), (3, name + " 1.0"), (4, name), (5, "Version 1.0"), (6, name) };
        var header = new Table().U16(0, entries.Length, 6 + entries.Length * 12);
        var text = new Table();
        foreach (var (id, value) in entries)
        {
            byte[] bytes = Encoding.BigEndianUnicode.GetBytes(value);
            header.U16(3, 1, 0x409, id, bytes.Length, (int)text.data.Length);
            text.Bytes(bytes);
        }
        return header.Bytes(text.data.ToArray()).Padded();
    }

    static byte[] Assemble(SortedDictionary<string, byte[]> tables)
    {
        int power = 1, log = 0;
        while (power * 2 <= tables.Count) { power *= 2; log++; }

        var file = new Table().U32(0x00010000).U16(tables.Count, power * 16, log, (tables.Count - power) * 16);
        long offset = 12 + tables.Count * 16, headOffset = 0;
        foreach (var pair in tables)
        {
            if (pair.Key == "head") headOffset = offset;
            file.Bytes(Encoding.ASCII.GetBytes(pair.Key)).U32(Checksum(pair.Value), offset, pair.Value.Length);
            offset += pair.Value.Length;
        }
        foreach (var pair in tables) file.Bytes(pair.Value);

        // La suma de todo el fichero ha de dar un valor fijo: se compensa en la tabla head
        byte[] bytes = file.data.ToArray();
        long adjust = (0xB1B0AFBAL - Checksum(bytes)) & 0xFFFFFFFFL;
        for (int i = 0; i < 4; i++) bytes[headOffset + 8 + i] = (byte)(adjust >> (24 - i * 8));
        return bytes;
    }

    static long Checksum(byte[] data)
    {
        long sum = 0;
        for (int i = 0; i < data.Length; i += 4)
            sum += ((long)data[i] << 24) | ((long)data[i + 1] << 16) | ((long)data[i + 2] << 8) | data[i + 3];
        return sum & 0xFFFFFFFFL;
    }
}
