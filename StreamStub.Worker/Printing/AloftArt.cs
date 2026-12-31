using SkiaSharp;
using static StreamStub.Worker.Printing.AloftDraw;

namespace StreamStub.Worker.Printing;

// Holiday headwear for the wanderers, as on the dashboard.
public enum AloftHat
{
    None,
    Santa,
    Party
}

// The Aloft dashboard's characters and props, redrawn in black and white for the slips.
// The shapes are the ones in wwwroot/layouts/aloft-art.js; only the colours became tones.
internal static class AloftArt
{
    // Same order as GUYS in aloft-art.js, because the index comes from the same hash.
    private static readonly (string Title, Action<SKCanvas> Draw)[] Wanderers =
    [
        ("The Raincoat Frog", RaincoatFrog),
        ("The Fox Courier", FoxCourier),
        ("The Walking Kettle", WalkingKettle),
        ("The Mushroom", Mushroom),
        ("The Owl Scholar", OwlScholar),
        ("The Bucket Knight", BucketKnight),
        ("The Star Cat", StarCat),
        ("The Lantern Ghost", LanternGhost),
        ("The Cactus Gardener", CactusGardener),
        ("The Penguin Postie", PenguinPostie),
        ("The Deep Diver", DeepDiver),
        ("The Hedgehog Baker", HedgehogBaker),
    ];

    // Where the brim of a hat sits on each wanderer, and how wide and tilted it is.
    private static readonly (float X, float Y, float Width, float Tilt)[] Heads =
    [
        (50, 19, 40, -.08f),
        (50, 24, 34, 0),
        (50, 30, 30, .06f),
        (50, 11, 40, .1f),
        (50, 17, 38, -.06f),
        (50, 14, 40, .05f),
        (50, 23, 36, 0),
        (48, 10, 40, -.12f),
        (46, 18, 34, -.08f),
        (50, 18, 36, 0),
        (50, 10, 38, .08f),
        (50, 24, 36, -.05f),
    ];

    // The dashboard's hash of the login, so a streamer is the same wanderer on paper as on the page.
    // (The page hands out a different one only when two live streamers would share it.)
    public static uint Hash(string login) => login.Aggregate(7u, (hash, c) => unchecked(hash * 31 + c));

    public static int WandererFor(string login) => (int)(Hash(login) % (uint)Wanderers.Length);

    public static string TitleOf(int wanderer) => Wanderers[wanderer].Title;

    // size is the width; the feet stand at (x, y).
    public static void Wanderer(SKCanvas canvas, int index, float x, float y, float size, AloftHat hat, bool shadow = true)
    {
        canvas.Save();
        canvas.Translate(x - size / 2, y - size * 1.14f);
        canvas.Scale(size / 100);
        if (shadow)
            Dot(canvas, 52, 114, 34, Tone.Black, 6);

        Wanderers[index].Draw(canvas);

        if (hat != AloftHat.None)
        {
            var head = Heads[index];
            canvas.Translate(head.X, head.Y);
            canvas.RotateRadians(head.Tilt);
            canvas.Scale(head.Width / 40);
            if (hat == AloftHat.Santa)
                SantaHat(canvas);
            else
                PartyHat(canvas);
        }

        canvas.Restore();
    }

    // Props are drawn on an 80 x 110 grid and stand at (x, y).
    public static void Prop(SKCanvas canvas, Action<SKCanvas> prop, float x, float y, float width)
    {
        canvas.Save();
        canvas.Translate(x - width / 2, y - width * 1.25f);
        canvas.Scale(width / 80);
        prop(canvas);
        canvas.Restore();
    }

    // The printer as a monument, on a 140 x 130 grid.
    public static void Printer(SKCanvas canvas, float x, float y, float width)
    {
        canvas.Save();
        canvas.Translate(x - width / 2, y - width * 108 / 140);
        canvas.Scale(width / 140);
        PrinterMonument(canvas);
        canvas.Restore();
    }

    // The wanderers stand on a 100 x 124 grid with their feet at y 116.
    private static void Boots(SKCanvas g, Tone tone = Tone.Dense)
    {
        P(g, "M34 98h13v16q-9 4-17 0q0-5 4-6z", tone);
        P(g, "M53 98h13v10q5 1 5 6q-9 4-18 0z", tone);
    }

    private static void RaincoatFrog(SKCanvas g)
    {
        Boots(g);
        P(g, "M32 60Q50 50 68 60L77 102Q50 112 23 102Z", Tone.Dots);
        P(g, "M70 66q14 6 13 22l-8 2q-2-12-9-14z", Tone.Dots);
        P(g, Oval(79, 92, 5), Tone.White, 2);
        Line(g, "M50 62V106", 2);
        Dot(g, 55, 74, 2);
        Dot(g, 55, 88, 2);
        P(g, "M18 44Q18 14 50 14Q82 14 82 44Q82 68 50 68Q18 68 18 44Z", Tone.Dots);
        P(g, "M26 46Q26 28 50 28Q74 28 74 46Q74 63 50 63Q26 63 26 46Z", Tone.White, 5);
        P(g, Oval(36, 28, 9), Tone.White, 3);
        P(g, Oval(64, 28, 9), Tone.White, 3);
        Eyes(g, 37, 65, 29, 4);
        Line(g, "M36 50Q50 59 64 50");
    }

    private static void FoxCourier(SKCanvas g)
    {
        P(g, "M66 92Q96 98 92 66Q88 58 82 66Q82 80 64 80Z", Tone.Hatch);
        P(g, "M92 66Q88 58 82 66L83 74Q90 76 92 66Z", Tone.White, 0);
        Boots(g, Tone.Black);
        P(g, "M33 62Q50 54 67 62L72 102H28Z", Tone.Dense);
        P(g, "M27 62Q50 74 73 62L70 54H30Z", Tone.White, 3);
        Line(g, "M34 66L64 88", 4, true);
        P(g, "M58 84h20v17q-10 4-20 0z", Tone.White);
        Line(g, "M58 90h20");
        P(g, "M20 34L18 6Q32 8 40 20Q50 17 60 20Q68 8 82 6L80 34Q84 48 50 64Q16 48 20 34Z", Tone.Hatch, 0, 0);
        P(g, "M22 38Q36 40 46 50L50 63Q22 52 19 40Z", Tone.White, 0, 0, 0);
        P(g, "M78 38Q64 40 54 50L50 63Q78 52 81 40Z", Tone.White, 0, 0, 0);
        Line(g, "M20 34L18 6Q32 8 40 20Q50 17 60 20Q68 8 82 6L80 34Q84 48 50 64Q16 48 20 34Z");
        P(g, "M23 24L23 12L34 21Z", Tone.Black, 0, 0);
        P(g, "M77 24L77 12L66 21Z", Tone.Black, 0, 0);
        foreach (var x in new[] { 37, 63 })
            Dot(g, x, 38, 6, Tone.White, 7);
        Eyes(g, 37, 63, 38, 3.6);
        P(g, Oval(50, 54, 4.5, 3.4), Tone.Black, 0, 0);
    }

    private static void WalkingKettle(SKCanvas g)
    {
        P(g, "M36 96h8v14h-11q0-5 3-6z", Tone.White, 3);
        P(g, "M56 96h8v8q4 1 5 6H56z", Tone.White, 3);
        Line(g, "M27 44Q20 8 50 8Q80 8 73 44", 9);
        Line(g, "M27 44Q20 8 50 8Q80 8 73 44", 3.4, true);
        P(g, "M78 60Q92 58 90 40L99 37Q102 74 78 82Z", Tone.Dots);
        P(g, "M26 46Q50 34 74 46Q88 64 82 86Q74 101 50 101Q26 101 18 86Q12 64 26 46Z", Tone.Dots, 11);
        P(g, "M26 47Q50 57 74 47Q68 34 50 34Q32 34 26 47Z", Tone.White);
        P(g, Oval(50, 32, 6), Tone.Dense, 2);
        P(g, "M27 62Q50 56 73 62Q76 74 71 82Q50 88 29 82Q24 74 27 62Z", Tone.Black, 0, 0);
        Dot(g, 40, 71, 5, Tone.White, 6);
        Dot(g, 60, 71, 5, Tone.White, 6);
        Dot(g, 24, 90, 2);
        Dot(g, 76, 90, 2);
        foreach (var (x, y, r) in new[] { (94, 26, 5), (89, 15, 7), (97, 5, 4) })
            P(g, Oval(x, y, r), Tone.White, 2, 0, 1.8);
    }

    private static void Mushroom(SKCanvas g)
    {
        Boots(g, Tone.White);
        P(g, "M34 52Q50 48 66 52Q76 84 70 100Q50 110 30 100Q24 84 34 52Z", Tone.White, 9);
        P(g, "M29 84Q50 92 71 84L72 101Q50 110 28 101Z", Tone.Black, 0);
        Line(g, "M40 92v8M50 94v9M60 92v8", 2, true);
        P(g, "M4 46Q10 6 50 6Q90 6 96 46Q74 60 50 58Q26 60 4 46Z", Tone.Dense, 12, 3);
        foreach (var (x, y, r) in new[] { (30, 24, 8), (55, 17, 6), (74, 32, 8), (48, 39, 6), (18, 42, 5) })
            Dot(g, x, y, r, Tone.White, r * .8);
        Eyes(g, 41, 59, 69, 3.4);
        Line(g, "M46 77Q50 81 54 77");
        Line(g, "M31 75h5M64 75h5", 1.6);
    }

    private static void OwlScholar(SKCanvas g)
    {
        P(g, "M38 104l-5 10h12zM60 104l-4 10h12z", Tone.White, 0);
        P(g, "M24 28Q16 14 20 8Q36 16 50 14Q64 16 80 8Q84 14 76 28Q90 70 76 96Q50 114 24 96Q10 70 24 28Z", Tone.Hatch, 11, 3);
        P(g, "M34 62Q50 54 66 62Q74 82 62 98Q50 104 38 98Q26 82 34 62Z", Tone.White, 5);
        Line(g, "M40 72l4 4 4-4M52 72l4 4 4-4M46 82l4 4 4-4", 2);
        P(g, Oval(36, 38, 14), Tone.White, 3, 0, 3.4);
        P(g, Oval(64, 38, 14), Tone.White, 3, 0, 3.4);
        Eyes(g, 38, 62, 38, 5);
        P(g, "M45 47h10l-5 11z", Tone.White, 2);
        P(g, "M58 76L88 70L92 94L62 100Z", Tone.White);
        Line(g, "M66 82L84 78M67 88L80 85", 2);
        P(g, "M58 86Q70 78 74 86Q72 96 60 98Z", Tone.Dense, 0);
    }

    private static void BucketKnight(SKCanvas g)
    {
        P(g, "M30 58Q12 84 18 108Q36 100 44 104L64 60Z", Tone.Dense);
        Boots(g, Tone.White);
        P(g, "M34 60h32l6 40q-22 9-44 0z", Tone.White);
        P(g, "M29 86q21 7 42 0l1 8q-22 8-44 0z", Tone.Black, 0, 0);
        Line(g, "M84 104L80 40", 8);
        Line(g, "M84 104L80 40", 3, true);
        P(g, Oval(79, 28, 10, 14, -.06), Tone.White, 4);
        P(g, Oval(82, 82, 6), Tone.White, 2);
        P(g, "M22 60L28 14Q50 6 72 14L78 60Q50 70 22 60Z", Tone.Dots, 10);
        Line(g, "M28 17Q50 26 72 17", 2);
        P(g, "M28 36Q50 43 72 36L73 48Q50 55 27 48Z", Tone.Black, 0, 0);
        Dot(g, 40, 44, 3.4, Tone.White, 4.2);
        Dot(g, 60, 44, 3.4, Tone.White, 4.2);
        Line(g, "M23 58Q8 40 27 22", 3);
    }

    private static void StarCat(SKCanvas g)
    {
        P(g, "M70 100Q98 100 90 78Q88 70 94 66Q84 60 80 72Q84 90 66 90Z", Tone.Dots);
        P(g, "M36 56Q50 50 64 56Q80 84 80 108Q50 118 20 108Q20 84 36 56Z", Tone.Black, 0, 3);
        foreach (var (x, y) in new[] { (36, 82), (52, 96), (62, 78), (32, 102) })
            Star(g, x, y, 4.5, Tone.White);
        P(g, "M20 38L20 8L37 20Q50 16 63 20L80 8L80 38Q82 60 50 62Q18 60 20 38Z", Tone.White, 8);
        P(g, "M25 24L25 16L32 22Z", Tone.Black, 0, 0, 1);
        P(g, "M75 24L75 16L68 22Z", Tone.Black, 0, 0, 1);
        Eyes(g, 37, 63, 39, 4.6);
        P(g, "M47 47h6l-3 4z", Tone.Black, 0, 0, 1.5);
        Line(g, "M50 51Q46 56 43 53M50 51Q54 56 57 53", 1.8);
        Line(g, "M14 44l12 2M14 52l12-2M86 44l-12 2M86 52l-12-2", 1.6);
        P(g, "M34 58Q50 68 66 58L64 66Q50 73 36 66Z", Tone.White, 2);
        P(g, Oval(50, 69, 4.5), Tone.White, 2);
    }

    private static void LanternGhost(SKCanvas g)
    {
        P(g, "M22 52Q20 12 50 12Q80 12 78 52Q80 84 86 104Q78 112 70 103Q62 114 53 105Q44 114 36 104Q26 112 16 106Q22 82 22 52Z", Tone.White, 11);
        P(g, "M22 34Q50 44 78 34Q76 8 50 6Q24 8 22 34Z", Tone.Hatch);
        P(g, "M16 35Q50 50 84 35Q88 41 82 44Q50 57 18 44Q12 41 16 35Z", Tone.Dense, 4);
        P(g, "M64 14Q80 0 82 10Q78 20 68 24Z", Tone.White, 2);
        Eyes(g, 40, 60, 62, 4.4);
        P(g, Oval(50, 74, 4, 5), Tone.Black, 0, 0, 1.6);
        Line(g, "M28 74Q14 68 14 80", 3);
        P(g, "M6 82h16l2 18H4z", Tone.White, 3);
        Line(g, "M14 96V89", 3);
        P(g, "M4 80q10-9 20 0z", Tone.Black, 0);
        Line(g, "M3 101h22", 4);
    }

    private static void CactusGardener(SKCanvas g)
    {
        Boots(g);
        P(g, "M33 68Q14 68 15 48Q19 40 25 46Q24 58 33 58Z", Tone.Dots, 4);
        P(g, "M67 74Q87 74 85 54Q81 46 75 52Q76 64 67 64Z", Tone.Dots, 4);
        P(g, "M32 40Q32 16 50 16Q68 16 68 40V86H32Z", Tone.Dots, 9);
        Line(g, "M41 24v8M59 26v7M38 62v8M62 60v8M50 68v8", 2);
        P(g, "M29 84H71L66 105H34Z", Tone.Dense, 8);
        P(g, "M24 77H76V88H24Z", Tone.Hatch, 3);
        for (var i = 0; i < 5; i++)
            P(g, Oval(68 + Math.Cos(i * 1.257) * 7, 20 + Math.Sin(i * 1.257) * 7, 5.5), Tone.White, 2, 0, 1.8);
        Dot(g, 68, 20, 4);
        Eyes(g, 42, 58, 44, 3.6);
        Line(g, "M45 54Q50 59 55 54");
    }

    private static void PenguinPostie(SKCanvas g)
    {
        P(g, "M32 104l-9 12h24z", Tone.Hatch, 0);
        P(g, "M68 104l9 12H53z", Tone.Hatch, 0);
        P(g, "M50 14Q76 14 77 52Q88 96 70 106Q50 112 30 106Q12 96 23 52Q24 14 50 14Z", Tone.Black, 10);
        P(g, "M50 36Q68 26 69 52Q78 92 63 102Q50 106 37 102Q22 92 31 52Q32 26 50 36Z", Tone.White, 6);
        Eyes(g, 41, 59, 41, 4);
        P(g, "M43 48h14l-7 10z", Tone.Hatch, 2);
        P(g, "M26 60Q50 72 74 60L77 69Q50 83 23 69Z", Tone.Dense, 3);
        P(g, "M62 73L76 70L81 93L69 96Z", Tone.Dense, 3);
        P(g, "M9 76h26v19H9z", Tone.White, 3);
        Line(g, "M9 76l13 11 13-11");
        Dot(g, 22, 87, 3.4);
    }

    private static void DeepDiver(SKCanvas g)
    {
        Boots(g, Tone.Black);
        P(g, "M34 62h32l8 40q-24 10-48 0z", Tone.Dots, 9);
        Line(g, "M50 72v32", 2);
        P(g, "M30 84h40v8H30z", Tone.Dense, 2);
        P(g, Oval(25, 86, 6), Tone.Hatch, 2);
        P(g, Oval(75, 86, 6), Tone.Hatch, 2);
        P(g, "M43 3h14v8H43z", Tone.Dense, 2);
        P(g, Oval(50, 36, 30), Tone.Dots, 11);
        P(g, Oval(19, 38, 6, 9), Tone.Hatch, 2);
        P(g, Oval(81, 38, 6, 9), Tone.Hatch, 2);
        P(g, "M28 58h44l5 13H23z", Tone.Hatch, 4);
        foreach (var x in new[] { 31, 43, 57, 69 })
            Dot(g, x, 65, 2);
        P(g, Oval(50, 38, 19), Tone.White, 3);
        P(g, Oval(50, 38, 14), Tone.Black, 0, 0);
        Dot(g, 44, 38, 3.4, Tone.White, 4.2);
        Dot(g, 57, 38, 3.4, Tone.White, 4.2);
        Line(g, "M41 31Q45 27 50 27", 2.4, true);
        foreach (var (x, y, r) in new[] { (86, 16, 5.0), (93, 6, 3.4), (90, 27, 2.6) })
            P(g, Oval(x, y, r), Tone.White, 0, 0, 1.6);
    }

    private static void HedgehogBaker(SKCanvas g)
    {
        Boots(g);
        P(g, "M50 12L60 22L73 16L74 30L89 30L82 44L95 53L83 61L93 73L78 77L82 92L66 89L50 100L34 89L18 92L22 77L7 73L17 61L5 53L18 44L11 30L26 30L27 16L40 22Z", Tone.Hatch, 9);
        P(g, Oval(29, 36, 7), Tone.White, 2);
        P(g, Oval(71, 36, 7), Tone.White, 2);
        P(g, "M28 47Q50 22 72 47Q77 72 50 82Q23 72 28 47Z", Tone.White, 6);
        Eyes(g, 40, 60, 52, 3.8);
        P(g, Oval(50, 64, 5, 4), Tone.Black, 0, 0);
        Line(g, "M50 68v3M44 72Q50 76 56 72", 1.8);
        P(g, "M33 79h34l5 27q-22 8-44 0z", Tone.White, 6);
        Line(g, "M40 92h18v9H40z", 2);
        P(g, "M58 86q15-15 30 0v9H58z", Tone.Dots, 4);
        Line(g, "M66 83l4 8M74 80l4 9M82 83l3 7", 2);
    }

    public static void LanternPost(SKCanvas g)
    {
        Line(g, "M40 100V38", 7);
        P(g, "M30 20h20l3 20H27z", Tone.White, 3);
        Dot(g, 40, 31, 3.5, Tone.Black, 6);
        P(g, "M25 21q15-17 30 0z", Tone.Black, 0);
        P(g, "M32 98h16l3 6H29z", Tone.Black, 0);
        Line(g, "M18 30h-9M20 14l-7-5M62 30h9M60 14l7-5", 2.4);
    }

    public static void Tree(SKCanvas g)
    {
        Line(g, "M40 102Q36 80 41 56", 12);
        Line(g, "M39 98Q36 80 40 62", 3, true);
        P(g, "M12 54Q2 34 20 26Q24 4 44 8Q66 6 66 28Q82 40 66 56Q52 68 40 60Q22 68 12 54Z", Tone.Dots, 12);
        Line(g, "M22 34q6-7 12-1M38 20q6-6 12 0M32 48q6-6 12 0M50 38q5-5 10 0", 2);
    }

    public static void Crates(SKCanvas g)
    {
        P(g, "M16 76L40 66L64 76L40 87Z", Tone.White, 0);
        P(g, "M16 76L40 87V106L16 94Z", Tone.Dots, 0);
        P(g, "M64 76L40 87V106L64 94Z", Tone.Dense, 0, 0);
        P(g, "M28 58L42 52L55 58L42 65Z", Tone.White, 0);
        P(g, "M28 58L42 65V78L28 71Z", Tone.White, 0);
        P(g, "M55 58L42 65V78L55 71Z", Tone.Black, 0, 0);
    }

    public static void Signpost(SKCanvas g)
    {
        Line(g, "M40 102V44", 8);
        Line(g, "M39 100V46", 2.4, true);
        P(g, "M16 42H56L68 51L56 60H16Z", Tone.White, 4);
        P(g, "M62 66H28L18 73L28 80H62Z", Tone.Hatch, 0);
    }

    private static void SantaHat(SKCanvas g)
    {
        P(g, "M-20 0Q-14-26 4-30Q18-30 24-14Q14-20 12-12L20 0Z", Tone.Dense, 5);
        P(g, Oval(24, -11, 6), Tone.White, 2);
        P(g, "M-23-4Q0-11 23-4L23 4Q0-3-23 4Z", Tone.White, 2);
    }

    private static void PartyHat(SKCanvas g)
    {
        P(g, "M-15 0L0-34L15 0Q0 6-15 0Z", Tone.White, 5);
        Line(g, "M-10-8L8-16M-6-20L4-25", 4);
        P(g, Oval(0, -35, 4.5), Tone.Black, 0, 0);
    }

    private static void PrinterMonument(SKCanvas g)
    {
        P(g, "M10 86L70 58L130 86L70 116Z", Tone.White, 0);
        P(g, "M10 86L70 116V126L10 95Z", Tone.Dots, 0);
        P(g, "M130 86L70 116V126L130 95Z", Tone.Black, 0, 0);
        P(g, "M22 46Q22 42 27 44L70 65V108L26 87Q22 85 22 80Z", Tone.Dots, 0);
        P(g, "M118 46Q118 42 113 44L70 65V108L114 87Q118 85 118 80Z", Tone.Dense, 0, 0);
        P(g, "M24 43L66 24Q70 22 74 24L116 43Q120 45 116 47L74 66Q70 68 66 66L24 47Q20 45 24 43Z", Tone.White, 0);
        P(g, "M44 47L86 28L94 32L52 51Z", Tone.Black, 0, 0, 1);
        P(g, "M50 47L88 30V4L50 21Z", Tone.White, 0);
        Line(g, "M58 26L80 16M58 34L74 27", 2.4);
        P(g, "M28 58L64 76V84L28 66Z", Tone.White, 0);
        Dot(g, 82, 82, 4.5, Tone.White, 5.5);
        Dot(g, 94, 76, 4.5, Tone.White, 5.5);
    }
}
