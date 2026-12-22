using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void CoffeeLounge(Material blue, Material copper, Material tileFloor, Material wallPlaster, Material ledPanel)
        {
            // =========================================================================
            // MODERN 2014 INDOOR OFFICE COFFEE LOUNGE / BREAKROOM (100% INSIDE THE HQ!)
            // Spans X: [+1.5, +11.8], Z: [-5.6, +3.90], Y: [0.0, 3.44]
            // Panoramic interior glass curtain wall along North (Z = +4.0) looks out at the wooded campus!
            // =========================================================================
            var lounge = Group("Indoor 2014 Coffee Lounge", V.zero, group);
            var enamel = Mat("Coffee enamel", "25737a", .52f);
            var flint = Mat("Counter", "27242a", .56f);
            var cabinetMat = Mat("HQ Lounge Cabinet", "2b3540", .32f, .10f);
            var fridgeSteel = Mat("HQ Fridge Brushed Steel", "c4ccd2", .72f, .74f);
            var waterJug = Mat("HQ Water Jug Blue", "6aa8d6", .80f, .12f);

            // 1. Enclosed Indoor Floor & Solid 2014 Acoustic Drop Ceiling with Recessed Linear LEDs
            Box("Lounge tile floor", new V(6.65f, -.04f, -.85f), new V(10.5f, .08f, 9.7f), tileFloor, true, lounge);
            Box("Lounge seating wood inlay", new V(9.75f, .005f, 1.55f), new V(3.7f, .012f, 4.4f), SharedMat("Worn floorboards"), false, lounge);
            Box("Lounge ceiling", new V(6.65f, 3.44f, -.85f), new V(10.5f, .12f, 9.7f), urban.whiteTrim, false, lounge);
            // Architectural dark ceiling ribs & recessed 2014 linear LED light panels neatly aligned between ribs
            foreach (float rx in new[] { 2.4f, 6.4f, 10.6f })
                Box("Ceiling rib", new V(rx, 3.36f, -.85f), new V(.14f, .10f, 9.4f), urban.fasciaDark, false, lounge);
            foreach (float lx in new[] { 4.4f, 8.5f })
            {
                foreach (float lz in new[] { -3.2f, .6f })
                {
                    Box("Lounge LED housing", new V(lx, 3.37f, lz), new V(2.1f, .05f, .44f), urban.fasciaDark, false, lounge);
                    Box("Lounge LED light", new V(lx, 3.34f, lz), new V(1.98f, .03f, .34f), ledPanel, false, lounge);
                }
            }
            Lamp(new V(6.5f, 2.90f, .8f), "fff3df", 1.35f, 9.5f, lounge);
            Lamp(new V(9.4f, 2.85f, 1.9f), "f4f7ff", 1.25f, 8.5f, lounge);

            // 2. Enclosed Interior Walls + Panoramic North Glass Window Wall (BEHIND GLASS — 100% INDOORS!)
            // North interior sill & framing backing the panoramic HQ glass curtain wall at Z = +4.0
            Box("Lounge north kneewall", new V(6.65f, .38f, 3.84f), new V(10.4f, .76f, .18f), wallPlaster, true, lounge);
            Box("Lounge north sill", new V(6.65f, .79f, 3.84f), new V(10.4f, .06f, .30f), urban.precastDark, false, lounge);
            Box("Lounge north header", new V(6.65f, 3.30f, 3.84f), new V(10.4f, .28f, .22f), wallPlaster, false, lounge);

            // East Wall (X = +11.8): Warm Plaster + Vertical Walnut Acoustic Slat Accent Wall + Angkor Wat Artwork!
            Box("Lounge east wall", new V(11.82f, 1.72f, -.85f), new V(.18f, 3.44f, 9.7f), wallPlaster, true, lounge);
            Box("Lounge east skirting", new V(11.71f, .11f, -.85f), new V(.05f, .22f, 9.6f), oak, false, lounge);
            for (int i = 0; i < 20; i++)
                Box("Lounge wood slat", new V(11.68f, 1.72f, -.55f + i * .21f), new V(.08f, 3.22f, .085f), teak, false, lounge);
            Print("Art_AngkorWatHallway", new V(11.62f, 2.02f, 1.45f), 2.75f, 1.38f, 90f, lounge);
            Box("Lounge art frame", new V(11.66f, 2.02f, 1.45f), new V(.06f, 1.50f, 2.88f), oak, false, lounge);

            // South Wall (Z = -5.6): Built-in Breakroom Pantry Wall, Cabinets, Whiteboard, Fridge & Water Cooler!
            Box("Lounge south wall", new V(6.65f, 1.72f, -5.62f), new V(10.5f, 3.44f, .18f), wallPlaster, true, lounge);
            Box("Pantry lower counter", new V(6.0f, .44f, -5.18f), new V(6.2f, .88f, .72f), cabinetMat, true, lounge);
            Box("Pantry counter top", new V(6.0f, .90f, -5.18f), new V(6.3f, .05f, .78f), flint, false, lounge);
            Box("Pantry upper cabinets", new V(6.0f, 2.38f, -5.32f), new V(6.2f, .92f, .42f), oak, false, lounge);
            for (int c = 0; c < 6; c++)
                Rod("Cabinet handle", new V(3.35f + c * 1.05f, 2.05f, -5.09f), new V(3.35f + c * 1.05f, 2.25f, -5.09f), .018f, urban.chrome, lounge);
            // Microwave & stacked mugs/canisters on the back pantry counter
            Box("Microwave", new V(4.2f, 1.12f, -5.20f), new V(.62f, .38f, .42f), urban.fasciaDark, false, lounge);
            Box("Microwave glass", new V(4.14f, 1.12f, -4.98f), new V(.38f, .24f, .02f), urban.darkGlass, false, lounge);
            for (int k = 0; k < 5; k++)
                Drum("Coffee tin", new V(5.4f + k * .26f, 1.04f, -5.24f), .14f, .22f, k % 2 == 0 ? copper : linen, lounge);
            // Modern Office Whiteboard on South-East wall
            Print("Office_Whiteboard", new V(9.75f, 1.85f, -5.48f), 2.15f, 1.32f, 180f, lounge);
            Box("Whiteboard frame", new V(9.75f, 1.85f, -5.51f), new V(2.26f, 1.42f, .04f), urban.chrome, false, lounge);
            // Tall Stainless-Steel Modern Office Refrigerator & Hot/Cold Water Dispenser along South-East corner!
            Box("Office fridge", new V(11.18f, 1.02f, -4.45f), new V(.82f, 2.04f, .86f), fridgeSteel, true, lounge);
            Box("Fridge seam", new V(10.76f, 1.24f, -4.45f), new V(.03f, .02f, .84f), urban.fasciaDark, false, lounge);
            Rod("Fridge handle U", new V(10.74f, 1.36f, -4.12f), new V(10.74f, 1.82f, -4.12f), .028f, urban.chrome, lounge);
            Rod("Fridge handle L", new V(10.74f, .76f, -4.12f), new V(10.74f, 1.14f, -4.12f), .028f, urban.chrome, lounge);
            Box("Water cooler body", new V(11.24f, .52f, -3.15f), new V(.44f, 1.04f, .44f), urban.whiteTrim, false, lounge);
            Drum("Water jug", new V(11.24f, 1.28f, -3.15f), .32f, .48f, waterJug, lounge);

            // West Glass Partition Wall (X = +1.5) dividing Indoor Coffee Lounge from Central Corridor (with wide entry!)
            Box("Lounge west base N", new V(1.5f, .42f, 2.45f), new V(.14f, .84f, 2.9f), wallPlaster, true, lounge);
            Box("Lounge west glass N", new V(1.5f, 1.88f, 2.45f), new V(.05f, 2.15f, 2.85f), urban.lobbyGlass, false, lounge);
            Box("Lounge west base S", new V(1.5f, .42f, -3.65f), new V(.14f, .84f, 4.0f), wallPlaster, true, lounge);
            Box("Lounge west glass S", new V(1.5f, 1.88f, -3.65f), new V(.05f, 2.15f, 3.95f), urban.lobbyGlass, false, lounge);
            Box("Lounge west header", new V(1.5f, 3.16f, -.85f), new V(.14f, .56f, 9.7f), wallPlaster, false, lounge);
            foreach (float mz in new[] { -5.55f, -3.6f, -1.65f, 1.0f, 2.45f, 3.80f })
                Box("Lounge west mullion", new V(1.5f, 1.72f, mz), new V(.12f, 3.44f, .09f), urban.fasciaDark, false, lounge);

            // 3. Hero INDOOR Espresso & Coffee Counter Island (X: [+2.3, +6.5], Z = +2.98, facing the sunlit North window!)
            Box("Espresso island", new V(4.4f, .445f, 2.98f), new V(4.20f, .89f, .76f), enamel, true, lounge);
            for (int i = 0; i < 34; i++)
                Box("Slat", new V(2.42f + .12f * i, .45f, 2.59f), new V(.085f, .817f, .039f), teak, false, lounge);
            Box("Black stone", new V(4.4f, .916f, 2.98f), new V(4.36f, .072f, .86f), flint, false, lounge);
            Rod("Foot rail", new V(2.40f, .143f, 2.42f), new V(6.40f, .143f, 2.42f), .042f, copper, lounge);

            for (int i = 0; i < 3; i++)
            {
                V p = new V(2.86f + i * .36f, 1.19f, 2.96f);
                Drum("Water boiler", p, .29f, .45f, i == 0 ? steel : copper, lounge);
                Ball("Lid", p + V.up * .235f, new V(.32f, .079f, .32f), steel, lounge);
                Rod("Tap", p + V.back * .14f, p + V.back * .25f, .046f, ink, lounge);
            }
            Box("Machine", new V(4.38f, 1.215f, 3.08f), new V(.79f, .51f, .445f), scarlet, false, lounge);
            Box("Drip tray", new V(4.38f, .973f, 2.81f), new V(.817f, .033f, .347f), steel, false, lounge);
            for (int i = -1; i <= 1; i++)
            {
                V p = new V(4.38f + .235f * i, 1.32f, 2.78f);
                Drum("Filter", p, .155f, .093f, steel, lounge);
                Rod("Filter handle", p, p + V.back * .163f, .033f, ink, lounge);
                Drum("Demitasse", p - V.up * .285f, .114f, .084f, linen, lounge);
            }
            // Sugar jar, stacked extra mugs & napkin caddy on the right end of the indoor coffee bar
            Drum("Sugar jar", new V(6.02f, 1.04f, 3.04f), .12f, .17f, linen, lounge);
            Drum("Spare cup A", new V(6.24f, 1.01f, 3.02f), .11f, .11f, linen, lounge);
            Drum("Spare cup B", new V(6.24f, 1.12f, 3.02f), .11f, .11f, linen, lounge);

            // Opharn's Coffee Cup on the Indoor Coffee Bar (exact geometry for stirring hand IK!)
            d.coffeeMug = Group("Black coffee", new V(5.45f, .952f, 2.74f), lounge);
            Drum("Saucer", V.up * .009f, .201f, .016f, linen, d.coffeeMug);
            Drum("Porcelain", V.up * .074f, .119f, .117f, linen, d.coffeeMug);
            Drum("Coffee", V.up * .133f, .105f, .003f, oak, d.coffeeMug);
            Rod("Spoon", V.up * .056f, V.up * .23f, .009f, steel, d.coffeeMug);
            for (int i = 0; i < 9; i++)
            {
                V Arc(float a) => new V(-.055f - .046f * Mathf.Sin(a * Mathf.PI / 9f), .077f + .034f * Mathf.Cos(a * Mathf.PI / 9f), 0f);
                Rod("Handle", Arc(i), Arc(i + 1), .011f, linen, d.coffeeMug);
            }

            // Three Warm Hanging Copper Pendant Lamps over the Indoor Coffee Bar
            for (int i = -1; i <= 1; i++)
            {
                V p = new V(4.42f + i * 1.32f, 2.40f, 2.80f);
                Rod("Cord", p, p + V.up * 1.02f, .012f, ink, lounge);
                Ball("Shell", p, new V(.39f, .26f, .39f), copper, lounge);
                Ball("Bulb", p - V.up * .101f, V.one * .166f, bulb, lounge);
                Lamp(p - V.up * .212f, "ffcb8c", 1.30f, 4.0f, lounge);
            }

            // 4. Indoor Lounge Café Tables, Stools & Indoor Potted Plants (cleanly framing Dara & Srey Mom!)
            for (int j = 0; j < 2; j++)
            {
                V p = new V(10.05f, 0f, .65f + j * 1.95f);
                Drum("Cafe table", p + V.up * .84f, .92f, .05f, teak, lounge);
                Drum("Stem", p + V.up * .42f, .09f, .82f, ink, lounge);
                Drum("Base", p + V.up * .025f, .52f, .05f, ink, lounge);
                foreach (int s in new[] { -1, 1 })
                {
                    Drum("Stool seat", p + new V(.76f * s, .52f, 0f), .38f, .06f, oak, lounge);
                    Drum("Stool stem", p + new V(.76f * s, .26f, 0f), .06f, .50f, ink, lounge);
                }
            }
            Plant(new V(11.15f, 0f, 3.25f), .95f);
            Plant(new V(2.15f, 0f, -4.95f), .85f);

            // =========================================================================
            // 5. PEACEFUL LANDSCAPED HQ REAR GROUNDS & WOODLAND OUTSIDE THE WINDOWS
            //    (Zero other buildings, zero vehicles — matching the standalone 2014 HQ!)
            // =========================================================================
            const float G = -0.63f;
            var campus = Group("Rear HQ landscaped campus and woodland", V.zero, group);

            Box("Rear concrete path", new V(0f, G + .04f, 6.2f), new V(44f, .10f, 2.5f), urban.paver, false, campus);
            Box("Rear path curb", new V(0f, G + .07f, 7.50f), new V(44f, .14f, .22f), urban.curb, false, campus);
            foreach (float bx in new[] { -14f, -6f, 2f, 10f, 18f })
                BuildCampusBollardLight(campus, new V(bx, G + .08f, 7.2f));

            // Matching wrought-iron rear compound perimeter fence with concrete pillars (Z = 12.2)
            for (int i = -9; i <= 9; i++)
            {
                float px = i * 4.1f;
                Box("Rear fence pillar", new V(px, G + .88f, 12.2f), new V(.38f, 1.76f, .38f), urban.precast, false, campus);
                Box("Rear pillar cap", new V(px, G + 1.80f, 12.2f), new V(.46f, .08f, .46f), urban.whiteTrim, false, campus);
                if (i < 9)
                {
                    float mx = px + 2.05f;
                    Box("Rear fence curb", new V(mx, G + .14f, 12.2f), new V(3.74f, .28f, .22f), urban.curb, false, campus);
                    Box("Rear fence rail top", new V(mx, G + 1.56f, 12.2f), new V(3.74f, .05f, .05f), urban.ironFence, false, campus);
                    Box("Rear fence rail mid", new V(mx, G + 1.28f, 12.2f), new V(3.74f, .04f, .04f), urban.ironFence, false, campus);
                    Box("Rear fence rail low", new V(mx, G + .34f, 12.2f), new V(3.74f, .04f, .04f), urban.ironFence, false, campus);
                    for (int b = 1; b < 16; b++)
                        Box("Rear picket", new V(px + .20f + b * (3.70f / 16f), G + .95f, 12.2f), new V(.026f, 1.26f, .026f), urban.ironFence, false, campus);
                }
            }

            // Quiet rear service lane & lush layered woodland beyond the fence (visible cleanly through the indoor windows!)
            Box("Rear service lane", new V(0f, G - .03f, 16.0f), new V(130f, .08f, 6.0f), urban.asphalt, false, campus);
            Box("Rear lane curb N", new V(0f, G + .06f, 19.05f), new V(130f, .14f, .22f), urban.curb, false, campus);

            BuildOrganicHedge(campus, new V(-18f, G + .04f, 8.6f), new V(20f, G + .04f, 8.6f), 14, .64f);
            BuildOrganicHedge(campus, new V(-26f, G + .04f, 20.4f), new V(34f, G + .04f, 20.4f), 16, .88f);

            float[] nearXs = { -20f, -11.5f, -3.5f, 5.2f, 13.8f, 22.5f, 31.0f };
            for (int t = 0; t < nearXs.Length; t++)
                plants.SpawnRealisticTree(campus, "Street mango", new V(nearXs[t], G, 10.2f + (t % 2) * .8f), 8.2f + (t % 3) * 1.6f, t * 67f, false);

            for (int row = 0; row < 3; row++)
            {
                float rz = 21.4f + row * 7.2f;
                int count = 14 + row * 2;
                for (int i = 0; i < count; i++)
                {
                    float u = i / (float)(count - 1);
                    float tx = Mathf.Lerp(-48f, 54f, u) + (((i * 19 + row * 7) % 5) - 2) * 1.1f;
                    float tz = rz + (((i * 11 + row * 13) % 5) - 2) * 1.1f;
                    float h = 13.0f + row * 2.8f + ((i * 7 + row * 3) % 4) * 1.4f;
                    plants.SpawnRealisticTree(campus, "Rear woodland tree", new V(tx, G, tz), h, (i * 53f + row * 97f) % 360f, false);
                    if (row == 0)
                    {
                        plants.SpawnRealisticTree(campus, "Rear understory tree", new V(tx + 2.2f, G - .40f, tz + 1.4f), 6.2f + (i % 3) * .8f, (i * 131f) % 360f, false);
                        plants.SpawnShrub(campus, "Rear woodland brush", new V(tx - 1.5f, G, tz - .9f), 2.3f + (i % 3) * .45f, (i * 79f) % 360f);
                    }
                }
            }
        }
    }
}
