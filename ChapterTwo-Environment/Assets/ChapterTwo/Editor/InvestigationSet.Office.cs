using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Office()
        {
            CityFront();

            var blue = Mat("Ink blue plaster", "233447", .12f);
            var copper = Mat("Burnished brass", "b37637", .55f, .41f);
            var glow = Mat("Reading light", "ffd896", .2f, 0f, null, 1f, 2f);
            var planks = SharedMat("Worn floorboards");
            var paper = Mat("Parchment", "e1c396");
            var cord = Mat("Red cord", "c8180c", .16f, 0f, null, 1f, .37f);
            var tileFloor = Mat("Terrazzo", "e3dfd2", .58f, .06f, "Office_FloorTile", 9f);
            var wallPlaster = Mat("HQ Interior Plaster", "e2dfd7", .16f, 0f);
            var leatherChair = Mat("HQ Executive Leather", "1e1b1a", .38f, .06f);
            var ledPanel = urban.coolLight;

            // =========================================================================
            // 1. OPHARN'S PRIVATE 2014 CO-MANAGER'S OFFICE (X: [-11.4, -1.5], Z: [-6.4, +3.9])
            // =========================================================================
            var mgr = Group("Opharn Co-Manager Office", V.zero, group);

            // Warm executive hardwood floor + Cambodian silk executive rug
            Box("Office subfloor", new V(-6.45f, -.09f, -1.25f), new V(10.0f, .14f, 10.4f), oak, true, mgr);
            for (int i = 0; i < 44; i++)
                Box("Floorboard", new V(-6.45f, -.012f, -6.30f + i * .234f), new V(9.9f, .024f, .228f), i % 6 == 1 ? teak : planks, false, mgr);
            Box("Executive silk rug", new V(-6.8f, .008f, -1.0f), new V(5.2f, .016f, 5.6f), SharedMat("Cambodian Ikat silk Sampot Hol"), false, mgr);

            // Clean 2014 architectural acoustic ceiling + recessed linear LED troffers (no antique ceiling fan!)
            d.fan = null;
            Box("Manager ceiling", new V(-6.45f, 3.44f, -1.25f), new V(10.0f, .12f, 10.4f), urban.whiteTrim, false, mgr);
            foreach (float lx in new[] { -9.2f, -4.6f })
            {
                foreach (float lz in new[] { -3.5f, 1.1f })
                {
                    Box("LED housing", new V(lx, 3.37f, lz), new V(2.15f, .05f, .44f), urban.fasciaDark, false, mgr);
                    Box("LED diffuser", new V(lx, 3.34f, lz), new V(2.04f, .03f, .34f), ledPanel, false, mgr);
                }
            }
            Lamp(new V(-8.2f, 2.85f, -1.0f), "ffedd2", 1.35f, 7.5f, mgr);
            Lamp(new V(-4.2f, 2.85f, -1.4f), "eef3ff", 1.05f, 7.0f, mgr);

            // West Wall (X = -11.4): Sleek 2014 Executive Window Bay with Horizontal Wood Blinds & Soft Daylight Glow
            float wx = -11.4f;
            Box("West apron", new V(wx, .39f, -1.25f), new V(.18f, .78f, 10.3f), wallPlaster, true, mgr);
            Box("West skirting", new V(wx + .08f, .11f, -1.25f), new V(.05f, .22f, 10.3f), oak, false, mgr);
            Box("West sill", new V(wx + .06f, .81f, -1.25f), new V(.34f, .07f, 10.3f), copper, false, mgr);
            for (int i = -4; i <= 3; i++)
                Box("Window jamb", new V(wx, 2.08f, i * 1.38f), new V(.20f, 2.68f, .075f), urban.fasciaDark, false, mgr);
            for (int i = 0; i < 26; i++)
                Box("Wooden blind", new V(wx + .04f, .90f + .096f * i, -1.25f), new V(.11f, .022f, 10.1f), teak, false, mgr).localEulerAngles = V.forward * -22f;
            for (int i = -3; i <= 2; i++)
                Box("Blind cord", new V(wx + .09f, 2.11f, i * 1.38f + .34f), new V(.014f, 2.48f, .012f), brass, false, mgr);
            // Warm daylight backing neatly tucked inside the solid West building wing (X = -12.7)
            for (int i = -2; i <= 2; i++)
            {
                V p = new V(-12.75f, 0f, -1.25f + i * 1.95f);
                Box("Daylight shaft", p + V.up * 1.72f, new V(.14f, 3.44f, 1.96f), i % 2 == 0 ? blue : teak, false, mgr);
                Box("Daylight panel", p + new V(.10f, 2.02f, 0f), new V(.05f, 2.25f, 1.62f), glow, false, mgr);
            }
            Lamp(new V(wx + .65f, 2.20f, -.8f), "ffc078", 1.35f, 5.2f, mgr);

            // North Interior Window Wall (Z = +3.85): Looks right out through the 2014 glass curtain wall onto the wooded lawn!
            Box("North kneewall", new V(-6.45f, .38f, 3.84f), new V(9.9f, .76f, .18f), wallPlaster, true, mgr);
            Box("North sill", new V(-6.45f, .79f, 3.84f), new V(9.9f, .06f, .28f), urban.precastDark, false, mgr);
            Box("North header", new V(-6.45f, 3.30f, 3.84f), new V(9.9f, .28f, .20f), wallPlaster, false, mgr);

            // South Wall (Z = -6.4): Executive Accent Wall with Walnut Acoustic Slats, Angkor Wat Painting, Credenza & Flag
            Box("South plaster wall", new V(-6.45f, 1.72f, -6.42f), new V(10.0f, 3.44f, .18f), wallPlaster, true, mgr);
            Box("South skirting", new V(-6.45f, .11f, -6.31f), new V(10.0f, .22f, .05f), oak, false, mgr);
            for (int i = 0; i < 18; i++)
                Box("Acoustic walnut slat", new V(-5.9f + i * .22f, 1.72f, -6.28f), new V(.085f, 3.22f, .08f), teak, false, mgr);
            // Executive low walnut credenza & neatly arranged case binders along South wall
            Box("Credenza body", new V(-4.2f, .44f, -5.88f), new V(3.8f, .86f, .64f), oak, true, mgr);
            Box("Credenza top", new V(-4.2f, .89f, -5.88f), new V(3.92f, .05f, .70f), teak, false, mgr);
            for (int b = 0; b < 14; b++)
            {
                float bx = -5.75f + b * .12f;
                Box("Case binder", new V(bx, 1.12f, -5.92f), new V(.085f, .38f, .28f), b % 3 == 0 ? blue : (b % 3 == 1 ? scarlet : ink), false, mgr);
            }
            Print("Art_AngkorWatHallway", new V(-4.75f, 2.15f, -6.22f), 2.65f, 1.32f, 180f, mgr);
            Box("Painting frame", new V(-4.75f, 2.15f, -6.26f), new V(2.80f, 1.46f, .06f), oak, false, mgr);
            // Standing Cambodian National Flag on polished brass executive stand in the South-East office corner
            V flagCorner = new V(-2.05f, 0f, -5.65f);
            Drum("Flag base", flagCorner + V.up * .04f, .42f, .08f, brass, mgr);
            Drum("Flag staff", flagCorner + V.up * 1.45f, .045f, 2.85f, brass, mgr);
            Ball("Flag finial", flagCorner + V.up * 2.90f, V.one * .11f, brass, mgr);
            Print("Flag_Cambodia", flagCorner + new V(-.52f, 2.28f, .04f), 1.04f, .66f, 165f, mgr);
            Plant(new V(-2.3f, 0f, 3.05f), .85f);

            // Executive Guest Meeting Corner on the East side of the Manager's rug (two leather armchairs + low table)
            Box("Guest table top", new V(-4.75f, .46f, -1.05f), new V(.95f, .06f, 1.45f), oak, false, mgr);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Rod("Table leg", new V(-4.75f + sx * .40f, 0f, -1.05f + sz * .62f), new V(-4.75f + sx * .40f, .44f, -1.05f + sz * .62f), .04f, urban.chrome, mgr);
            Box("Guest file", new V(-4.72f, .505f, -1.15f), new V(.30f, .02f, .38f), linen, false, mgr).localEulerAngles = V.up * 14f;
            foreach (float gz in new[] { -1.65f, -.45f })
            {
                var gc = Group("Executive guest chair", new V(-3.55f, 0f, gz), mgr);
                gc.localEulerAngles = V.up * -90f;
                Box("Guest seat", new V(0f, .45f, 0f), new V(.62f, .10f, .58f), leatherChair, false, gc);
                Box("Guest back", new V(0f, .76f, -.25f), new V(.60f, .56f, .09f), leatherChair, false, gc);
                foreach (int s in new[] { -1, 1 })
                    Box("Guest arm", new V(s * .30f, .62f, -.02f), new V(.07f, .06f, .44f), leatherChair, false, gc);
                foreach (int lx in new[] { -1, 1 })
                    foreach (int lz in new[] { -1, 1 })
                        Rod("Guest leg", new V(lx * .26f, 0f, lz * .24f), new V(lx * .26f, .44f, lz * .24f), .035f, urban.chrome, gc);
            }

            // Investigation Case Timeline Board cleanly mounted on the South-West wall beside Opharn's desk
            BuildEvidenceBoard(new V(-8.75f, 1.75f, -6.22f), 180f, 3.45f, mgr, paper, copper, glow, cord);

            // East Wall (X = -1.5): Sleek 2014 Black-Aluminum & Translucent Glass Manager Office Partition + Executive Door
            float ex = -1.5f;
            Box("Partition base wall", new V(ex, .42f, -1.25f), new V(.14f, .84f, 10.3f), wallPlaster, true, mgr);
            Box("Partition transom", new V(ex, 3.16f, -1.25f), new V(.14f, .56f, 10.3f), wallPlaster, false, mgr);
            Box("Partition glass N", new V(ex, 1.88f, 1.10f), new V(.05f, 2.15f, 5.45f), urban.lobbyGlass, false, mgr);
            Box("Partition glass S", new V(ex, 1.88f, -5.25f), new V(.05f, 2.15f, 2.20f), urban.lobbyGlass, false, mgr);
            foreach (float mz in new[] { -6.3f, -4.15f, -2.95f, -1.65f, .25f, 2.10f, 3.80f })
                Box("Partition mullion", new V(ex, 1.72f, mz), new V(.12f, 3.44f, .09f), urban.fasciaDark, false, mgr);
            Box("Partition rail mid", new V(ex, 2.88f, -1.25f), new V(.12f, .08f, 10.3f), urban.fasciaDark, false, mgr);
            // Solid walnut Manager Office door & stainless pull bar
            Box("Manager office door", new V(ex, 1.15f, -3.55f), new V(.08f, 2.30f, 1.12f), teak, true, mgr);
            Rod("Door pull", new V(ex - .09f, .92f, -3.14f), new V(ex - .09f, 1.38f, -3.14f), .028f, urban.chrome, mgr);

            // Opharn's Private Executive Desk Bay (keeps exact local desk coordinates for DeskHands()!)
            WritingBay(paper, copper, leatherChair, mgr);

            // =========================================================================
            // 2. CENTRAL MODERN OFFICE CORRIDOR (X: [-1.5, +1.5], Z: [-12.3, +3.9])
            //    Connects Opharn's Co-Manager Office (NW), Indoor Coffee Lounge (NE),
            //    Senior Manager / Director's Executive Office (SE), and Front Lobby (S).
            // =========================================================================
            var hall = Group("Central HQ Corridor", V.zero, group);
            Box("Hall tile floor", new V(0f, -.04f, -4.20f), new V(3.1f, .08f, 16.3f), tileFloor, true, hall);
            Box("Hall ceiling", new V(0f, 3.44f, -4.20f), new V(3.1f, .12f, 16.3f), urban.whiteTrim, false, hall);
            foreach (float lz in new[] { -10.2f, -7.2f, -4.2f, -1.2f, 1.8f })
                Box("Hall LED strip", new V(0f, 3.35f, lz), new V(1.65f, .04f, .28f), ledPanel, false, hall);
            // Corridor south end glass double entrance doors leading toward the main front reception lobby
            Box("Hall south header", new V(0f, 2.98f, -12.32f), new V(3.2f, .92f, .18f), wallPlaster, false, hall);
            Box("Hall south pier L", new V(-1.28f, 1.26f, -12.32f), new V(.54f, 2.52f, .18f), wallPlaster, true, hall);
            Box("Hall south pier R", new V(1.28f, 1.26f, -12.32f), new V(.54f, 2.52f, .18f), wallPlaster, true, hall);
            Box("Hall lobby glass door", new V(0f, 1.24f, -12.32f), new V(2.02f, 2.48f, .05f), urban.lobbyGlass, false, hall);
            Box("Hall lobby mullion C", new V(0f, 1.24f, -12.32f), new V(.07f, 2.52f, .12f), urban.fasciaDark, false, hall);
            foreach (int s in new[] { -1, 1 })
                Rod("Hall lobby pull", new V(s * .14f, .96f, -12.24f), new V(s * .14f, 1.44f, -12.24f), .024f, urban.chrome, hall);
            // West corridor wall South of Opharn's office (Z: [-12.3, -6.4]) enclosing the Briefing Room wing
            Box("Hall SW wall", new V(-1.5f, 1.72f, -9.35f), new V(.16f, 3.44f, 5.95f), wallPlaster, true, hall);
            Box("Hall SW door", new V(-1.46f, 1.15f, -9.25f), new V(.08f, 2.30f, 1.10f), teak, false, hall);
            Rod("Hall SW pull", new V(-1.40f, .94f, -8.84f), new V(-1.40f, 1.38f, -8.84f), .024f, urban.chrome, hall);
            Box("Hall north kneewall", new V(0f, .38f, 3.84f), new V(3.1f, .76f, .18f), wallPlaster, true, hall);
            Box("Hall north sill", new V(0f, .79f, 3.84f), new V(3.1f, .06f, .28f), urban.precastDark, false, hall);
            Plant(new V(0f, 0f, 3.15f), .85f);

            // =========================================================================
            // 3. SENIOR MANAGER / DIRECTOR'S EXECUTIVE OFFICE (X: [+1.5, +11.8], Z: [-12.3, -5.8])
            //    100% Inside the 2014 HQ — permanent room for Opharn's permission talk (AskManager)!
            // =========================================================================
            DirectorOffice(blue, copper, paper, wallPlaster, leatherChair, ledPanel, planks);

            // =========================================================================
            // 4. INDOOR MODERN 2014 OFFICE COFFEE LOUNGE / BREAKROOM + REAR CAMPUS
            // =========================================================================
            CoffeeLounge(blue, copper, tileFloor, wallPlaster, ledPanel);
        }

        static void DirectorOffice(Material blue, Material copper, Material paper, Material wallPlaster, Material leatherChair, Material ledPanel, Material planks)
        {
            // Dedicated 2014 Senior Manager / Director's Executive Suite inside the South-East ground-floor wing.
            // Leader sits at (8.55, 0, -9.05) facing West (-90 deg) toward Opharn standing at (6.48, 1.58, -9.05).
            var dir = Group("Senior Manager Executive Office", V.zero, group);
            var blotter = Mat("Director leather blotter", "262022", .32f, .04f);
            var folderBlue = Mat("Director case folder", "1f344c", .18f, 0f);
            var phoneBody = Mat("Desk phone dark", "171a20", .38f, .12f);

            // 1. Rich Executive Hardwood Floor, Silk Rug & Recessed 2014 Architectural Ceiling
            Box("Director subfloor", new V(6.65f, -.09f, -9.05f), new V(10.5f, .14f, 6.6f), oak, true, dir);
            for (int i = 0; i < 28; i++)
                Box("Director floorboard", new V(6.65f, -.012f, -12.18f + i * .232f), new V(10.35f, .024f, .226f), i % 5 == 0 ? teak : planks, false, dir);
            Box("Director silk rug", new V(7.55f, .008f, -9.05f), new V(5.4f, .016f, 4.5f), SharedMat("Cambodian Ikat silk Sampot Hol"), false, dir);

            Box("Director ceiling", new V(6.65f, 3.44f, -9.05f), new V(10.5f, .12f, 6.6f), urban.whiteTrim, false, dir);
            foreach (float lx in new[] { 4.2f, 8.3f })
            {
                foreach (float lz in new[] { -10.75f, -7.35f })
                {
                    Box("Director LED housing", new V(lx, 3.37f, lz), new V(2.15f, .05f, .44f), urban.fasciaDark, false, dir);
                    Box("Director LED light", new V(lx, 3.34f, lz), new V(2.04f, .03f, .34f), ledPanel, false, dir);
                }
            }
            // Key + fill + gallery lighting tuned cleanly for the seated Senior Manager portrait shot!
            Lamp(new V(7.15f, 2.55f, -8.35f), "ffedd4", 1.55f, 7.2f, dir);
            Lamp(new V(6.25f, 2.40f, -10.35f), "dce8ff", 0.85f, 6.8f, dir);
            Lamp(new V(10.45f, 2.65f, -9.05f), "ffd69c", 1.15f, 4.8f, dir);

            // 2. Enclosed Executive Walls & Corridor Glass Partition
            // East Feature Wall (X = +11.82) — Backdrop directly behind the Senior Manager!
            Box("Director east wall", new V(11.82f, 1.72f, -9.05f), new V(.18f, 3.44f, 6.6f), wallPlaster, true, dir);
            Box("Director east skirting", new V(11.71f, .11f, -9.05f), new V(.05f, .22f, 6.5f), oak, false, dir);
            for (int i = 0; i < 24; i++)
                Box("Director walnut slat", new V(11.68f, 1.72f, -11.45f + i * .21f), new V(.08f, 3.22f, .085f), teak, false, dir);
            // Grand framed Angkor Wat artwork + brass picture light centered directly behind the Director!
            Print("Art_AngkorWatHallway", new V(11.61f, 2.02f, -9.05f), 2.85f, 1.42f, 90f, dir);
            Box("Director art frame", new V(11.65f, 2.02f, -9.05f), new V(.06f, 1.54f, 2.98f), oak, false, dir);
            Box("Director picture light", new V(11.44f, 2.86f, -9.05f), new V(.14f, .055f, 1.65f), copper, false, dir);
            // Low dark walnut executive credenza beneath the Angkor Wat backdrop
            Box("Director credenza", new V(11.24f, .44f, -9.05f), new V(.62f, .86f, 3.25f), oak, true, dir);
            Box("Director credenza top", new V(11.24f, .89f, -9.05f), new V(.68f, .05f, 3.36f), teak, false, dir);
            for (int b = 0; b < 9; b++)
                Box("Director binder", new V(11.26f, 1.11f, -10.25f + b * .13f), new V(.28f, .38f, .09f), b % 3 == 0 ? blue : (b % 3 == 1 ? scarlet : ink), false, dir);
            // Standing Cambodian National Flag on polished brass stand in the North-East corner (visible to Manager's right!)
            V flagPos = new V(10.95f, 0f, -6.68f);
            Drum("Director flag base", flagPos + V.up * .04f, .44f, .08f, brass, dir);
            Drum("Director flag staff", flagPos + V.up * 1.45f, .045f, 2.85f, brass, dir);
            Ball("Director flag finial", flagPos + V.up * 2.90f, V.one * .11f, brass, dir);
            Print("Flag_Cambodia", flagPos + new V(-.06f, 2.24f, -.52f), 1.04f, .66f, 74f, dir);
            // Executive potted plant in South-East corner (visible to Manager's left!)
            Plant(new V(10.90f, 0f, -11.42f), 1.02f);

            // North Wall (Z = -5.80) — Backs cleanly against Coffee Lounge wall with warm executive paneling & bookcase
            Box("Director north wall", new V(6.65f, 1.72f, -5.80f), new V(10.5f, 3.44f, .18f), wallPlaster, true, dir);
            Box("Director north skirting", new V(6.65f, .11f, -5.91f), new V(10.4f, .22f, .05f), oak, false, dir);
            // Executive archive bookcase along North wall
            Box("North bookcase back", new V(7.65f, 1.25f, -6.02f), new V(3.2f, 2.48f, .38f), oak, true, dir);
            for (int sh = 0; sh < 5; sh++)
            {
                float sy = .38f + sh * .48f;
                Box("Bookcase shelf", new V(7.65f, sy, -6.05f), new V(3.04f, .045f, .36f), teak, false, dir);
                for (int k = 0; k < 12; k++)
                    Box("Archive volume", new V(6.32f + k * .22f, sy + .18f, -6.04f), new V(.14f, .30f, .24f),
                        (k + sh) % 3 == 0 ? blue : ((k + sh) % 3 == 1 ? ink : scarlet), false, dir);
            }

            // South Wall (Z = -12.30) — Quiet interior wall facing the front HQ atrium with sleek blinds & side table
            Box("Director south wall", new V(6.65f, 1.72f, -12.30f), new V(10.5f, 3.44f, .18f), wallPlaster, true, dir);
            Box("Director south skirting", new V(6.65f, .11f, -12.19f), new V(10.4f, .22f, .05f), oak, false, dir);
            Box("South cabinet", new V(6.45f, .45f, -11.86f), new V(3.4f, .88f, .56f), oak, true, dir);
            Box("South cabinet top", new V(6.45f, .91f, -11.86f), new V(3.5f, .05f, .62f), teak, false, dir);
            Print("Office_Whiteboard", new V(6.45f, 2.02f, -12.18f), 2.45f, 1.28f, 180f, dir);
            Box("Director board frame", new V(6.45f, 2.02f, -12.20f), new V(2.56f, 1.38f, .04f), urban.chrome, false, dir);

            // West Wall (X = +1.50) — Sleek 2014 Black-Aluminum & Glass Executive Partition + Walnut Director Door
            Box("Director west base", new V(1.5f, .42f, -9.05f), new V(.14f, .84f, 6.5f), wallPlaster, true, dir);
            Box("Director west transom", new V(1.5f, 3.16f, -9.05f), new V(.14f, .56f, 6.5f), wallPlaster, false, dir);
            Box("Director west glass N", new V(1.5f, 1.88f, -7.15f), new V(.05f, 2.15f, 2.55f), urban.lobbyGlass, false, dir);
            Box("Director west glass S", new V(1.5f, 1.88f, -11.05f), new V(.05f, 2.15f, 2.30f), urban.lobbyGlass, false, dir);
            foreach (float mz in new[] { -12.20f, -9.85f, -8.55f, -5.88f })
                Box("Director west mullion", new V(1.5f, 1.72f, mz), new V(.12f, 3.44f, .09f), urban.fasciaDark, false, dir);
            Box("Director office door", new V(1.5f, 1.15f, -9.20f), new V(.08f, 2.30f, 1.18f), teak, true, dir);
            Rod("Director door pull", new V(1.41f, .94f, -8.78f), new V(1.41f, 1.40f, -8.78f), .028f, urban.chrome, dir);

            // 3. Senior Manager's Grand Executive Desk & High-Back Leather Chair (exact seated fit at X = 8.55, Z = -9.05!)
            var desk = Group("Senior Manager Desk", new V(8.55f, 0f, -9.05f), dir);
            // High-back executive leather chair (centered cleanly for TeamLeader facing -X at local origin)
            Box("Director seat", new V(.04f, .45f, 0f), new V(.56f, .10f, .54f), leatherChair, false, desk);
            Box("Director backrest", new V(.30f, .92f, 0f), new V(.09f, .86f, .54f), leatherChair, false, desk);
            foreach (int s in new[] { -1, 1 })
                Box("Director armrest", new V(.04f, .64f, s * .29f), new V(.42f, .055f, .065f), leatherChair, false, desk);
            Drum("Director chair stem", new V(.04f, .23f, 0f), .08f, .42f, urban.chrome, desk);
            Drum("Director chair base", new V(.04f, .05f, 0f), .62f, .05f, urban.fasciaDark, desk);

            // Grand walnut executive desk positioned cleanly at local X = -0.72 (back edge at -0.32m in front of seated Director!)
            Box("Director desk top", new V(-.72f, .74f, 0f), new V(.84f, .075f, 2.32f), oak, true, desk);
            Box("Director desk blotter", new V(-.70f, .782f, .02f), new V(.54f, .008f, 1.18f), blotter, false, desk);
            Box("Director modesty panel", new V(-1.08f, .39f, 0f), new V(.06f, .68f, 1.88f), teak, false, desk);
            foreach (int s in new[] { -1, 1 })
                Box("Director desk pedestal", new V(-.72f, .37f, s * .92f), new V(.76f, .72f, .42f), teak, true, desk);

            // Executive desk props (carefully kept low or off-center so they NEVER block the Director's face or torso!)
            // Stacked active case files on Director's left side
            for (int f = 0; f < 4; f++)
                Box("Director file", new V(-.74f, .792f + f * .014f, -.56f), new V(.28f, .012f, .34f), f % 2 == 0 ? folderBlue : paper, false, desk)
                    .localEulerAngles = V.up * (f * 4f - 5f);
            // Open case brief paper in center blotter
            Box("Director brief sheet", new V(-.66f, .790f, .06f), new V(.24f, .006f, .31f), linen, false, desk).localEulerAngles = V.up * 7f;
            // Brass executive nameplate on front-right edge facing Opharn
            Box("Director nameplate base", new V(-1.02f, .825f, .44f), new V(.07f, .085f, .34f), oak, false, desk);
            Box("Director nameplate brass", new V(-1.058f, .828f, .44f), new V(.01f, .058f, .30f), brass, false, desk);
            // Sleek office desk telephone on Director's far left side
            Box("Director phone base", new V(-.74f, .815f, -.90f), new V(.22f, .07f, .24f), phoneBody, false, desk);
            Box("Director handset", new V(-.74f, .862f, -.90f), new V(.055f, .04f, .22f), phoneBody, false, desk);
            // Classic executive brass & emerald-jade reading lamp on Director's far right corner (casts warm side glow, clear of torso!)
            Drum("Director lamp base", new V(-.78f, .795f, .84f), .21f, .04f, copper, desk);
            Rod("Director lamp stem", new V(-.78f, .80f, .84f), new V(-.78f, 1.28f, .84f), .022f, copper, desk);
            Ball("Director lamp shade", new V(-.74f, 1.29f, .84f), new V(.19f, .14f, .35f), Mat("Director jade shade", "165344", .78f), desk);

            // Two executive visitor chairs neatly angled to the left & right in front of the desk (center aisle clear for Opharn!)
            foreach (int s in new[] { -1, 1 })
            {
                var vc = Group("Director visitor chair", new V(6.62f, 0f, -9.05f + s * 1.18f), dir);
                vc.localEulerAngles = V.up * (90f - s * 16f);
                Box("Visitor seat", new V(0f, .44f, 0f), new V(.58f, .09f, .54f), leatherChair, false, vc);
                Box("Visitor back", new V(0f, .74f, -.23f), new V(.56f, .52f, .08f), leatherChair, false, vc);
                foreach (int a in new[] { -1, 1 })
                    Box("Visitor arm", new V(a * .28f, .60f, -.02f), new V(.06f, .05f, .40f), leatherChair, false, vc);
                foreach (int lx in new[] { -1, 1 })
                    foreach (int lz in new[] { -1, 1 })
                        Rod("Visitor leg", new V(lx * .24f, 0f, lz * .22f), new V(lx * .24f, .43f, lz * .22f), .032f, urban.chrome, vc);
            }
            Plant(new V(2.35f, 0f, -6.55f), .85f);
        }

        static void BuildEvidenceBoard(V position, float angle, float width, Transform parent, Material paper, Material copper, Material glow, Material cord)
        {
            Transform b = Group("Witness timeline", position, parent);
            b.localEulerAngles = V.up * angle;
            Box("Bevel", V.forward * .08f, new V(width + .15f, 2.02f, .12f), oak, true, b);
            Box("Cork", V.zero, new V(width, 1.88f, .05f), teak, false, b);
            V last = V.zero;
            for (int i = 0; i < 15; i++)
            {
                V q = new V((i % 5 - 2.0f) * width * .175f + R(-.07f, .07f), (i / 5 - 1) * .56f + R(-.07f, .07f), -.036f);
                var note = Group("Statement", q, b);
                note.localEulerAngles = V.forward * R(-10f, 10f);
                Box("Page", V.zero, new V(.34f, .44f, .007f), i % 4 == 0 ? paper : linen, false, note);
                if (i % 3 == 0) Box("Negative", new V(0f, .04f, -.01f), new V(.29f, .26f, .008f), glass, false, note);
                else for (int row = 0; row < 7; row++)
                    Box("Ink", new V(-.024f, .12f - row * .04f, -.007f), new V(R(.12f, .24f), row == 0 ? .02f : .006f, .003f), ink, false, note);
                V pin = q + new V(0f, .185f, -.048f);
                Ball("Pin", pin, V.one * .048f, cord, b);
                if (i > 0 && i % 4 != 0) Rod("Link", last, pin, .009f, cord, b);
                last = pin;
            }
            Box("Picture light", new V(0f, 1.04f, -.26f), new V(width * .76f, .052f, .076f), copper, false, b);
            Box("Strip", new V(0f, 1.00f, -.26f), new V(width * .74f, .018f, .048f), glow, false, b);
            Lamp(new V(0f, .76f, -.68f), "ffcc84", 1.15f, 3.2f, b);
        }

        static void WritingBay(Material paper, Material copper, Material leatherChair, Transform parent)
        {
            // Opharn's Executive Manager Desk facing the corridor door (keeps exact DeskPoint local frame!)
            var desk = Group("Opharn / Manager Executive Desk", new V(-8.35f, 0f, -1.05f), parent);
            desk.localRotation = Quaternion.LookRotation(new V(-1.5f,0,-3.55f) - desk.localPosition);

            // Main executive walnut desk + L-shaped manager side return + modesty panel
            Box("Writing surface", new V(0f, .74f, .724f), new V(2.58f, .08f, 1.10f), oak, true, desk);
            Box("Leather inset", new V(.08f, .783f, .689f), new V(1.56f, .009f, .943f), Mat("Oxblood", "562624"), false, desk);
            Box("Modesty panel", new V(0f, .40f, 1.18f), new V(2.26f, .66f, .06f), teak, false, desk);
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Desk pedestal", new V(s * 1.04f, .37f, .72f), new V(.44f, .72f, 1.02f), teak, true, desk);
                Box("Inlay", new V(s * .734f, .789f, .71f), new V(.007f, .003f, .89f), brass, false, desk);
            }
            // Side L-return credenza extending cleanly to Opharn's right (Manager executive layout!)
            Box("Executive return top", new V(1.62f, .72f, .08f), new V(.68f, .065f, 1.68f), oak, true, desk);
            Box("Executive return leg", new V(1.62f, .36f, -.66f), new V(.62f, .70f, .12f), teak, true, desk);

            // High-back executive leather manager chair behind the desk
            var chair = Group("Executive chair", new V(0f, 0f, -.04f), desk);
            Box("Seat cushion", new V(0f, .47f, 0f), new V(.58f, .10f, .54f), leatherChair, false, chair);
            Box("High backrest", new V(0f, .92f, -.25f), new V(.54f, .82f, .09f), leatherChair, false, chair);
            foreach (int s in new[] { -1, 1 })
                Box("Armrest", new V(s * .30f, .66f, -.02f), new V(.06f, .05f, .40f), leatherChair, false, chair);
            Drum("Chair column", new V(0f, .24f, 0f), .08f, .42f, urban.chrome, chair);
            Drum("Chair base", new V(0f, .05f, 0f), .62f, .05f, urban.fasciaDark, chair);

            // Sleek field laptop with recessed keyboard, trackpad & independently lit display (exact DeskHands coordinates!)
            Box("Notebook computer", new V(0f, .799f, .46f), new V(.446f, .026f, .326f), steel, false, desk);
            Box("Trackpad", new V(0f, .813f, .344f), new V(.109f, .003f, .067f), glass, false, desk);
            for (int r = 0; r < 6; r++) for (int j = 0; j < 14; j++)
                Box("Key", new V(-.187f + .0286f * j, .818f, .412f + r * .031f), new V(.026f, .011f, .026f), ink, false, desk);
            Box("Lid", new V(0f, .969f, .638f), new V(.446f, .32f, .021f), ink, false, desk);
            d.screen = Box("Panel", new V(0f, .971f, .626f), new V(.416f, .278f, .004f), Mat("Phosphor", "122834", .06f, 0f, null, 1f, .58f), false, desk);
            d.report = Group("Field log", new V(-.191f, 1.088f, .621f), desk).gameObject.AddComponent<TextMesh>();
            d.report.fontSize = 56; d.report.characterSize = .00275f; d.report.color = ColorOf("baf1e1");
            d.report.text = "PHNOM PENH, 2014";

            // Case files, leather field bag, Svay Chrum 2010 family photo & executive brass-emerald lamp
            d.files = Group("Writs", new V(-.477f, .81f, .51f), desk);
            for (int i = 0; i < 9; i++)
                Box("Receipts", V.up * (.003f * i), new V(.273f, .003f, .331f), i % 3 == 0 ? paper : linen, false, d.files).localEulerAngles = V.up * R(-11f, 11f);
            d.bag = Group("Canvas field bag", new V(-.91f, .98f, .49f), desk);
            Box("Leather", V.down * .039f, new V(.19f, .3f, .42f), oak, false, d.bag);
            Box("Flap", new V(-.1f, .038f, 0f), new V(.022f, .138f, .41f), teak, false, d.bag);
            Box("Catch", new V(-.117f, -.018f, 0f), new V(.02f, .05f, .054f), brass, false, d.bag);
            Rod("Strap", new V(0f, .16f, -.09f), new V(0f, .16f, .09f), .026f, oak, d.bag);
            foreach (int s in new[] { -1, 1 }) Rod("Tab", new V(0f, .16f, s * .09f), new V(0f, .107f, s * .09f), .026f, oak, d.bag);

            d.frame = Group("Family keepsake", new V(.436f, .95f, .701f), desk);
            d.frame.localEulerAngles = V.up * 26f;
            Box("Walnut", new V(0f, -.009f, .028f), new V(.354f, .313f, .037f), teak, false, d.frame);
            Box("Paper", new V(0f, -.009f, .006f), new V(.327f, .284f, .007f), linen, false, d.frame);
            var stamp = Group("Print date", new V(.017f, -.122f, -.001f), d.frame).gameObject.AddComponent<TextMesh>();
            stamp.fontSize = 45; stamp.characterSize = .0021f; stamp.color = ColorOf("774530"); stamp.text = "SVAY CHRUM   2010";
            d.frame = Part("Family photograph", V.up * .011f, new V(.302f, .2265f, 1f), Mat("FamilyPhoto_SvayChrum2010", "ffffff", .34f, 0f, "Photo_FamilySvayChrum2010", 1f, .42f), PrimitiveType.Quad, false, d.frame);

            // Brass desk nameplate ("UNIT MANAGER") on the front corner of Opharn's desk
            Box("Nameplate block", new V(-.52f, .83f, 1.06f), new V(.34f, .09f, .07f), oak, false, desk);
            Box("Nameplate brass", new V(-.52f, .835f, 1.098f), new V(.30f, .06f, .01f), brass, false, desk);

            Drum("Base", new V(.83f, .809f, .859f), .234f, .043f, copper, desk);
            Rod("Reading lamp", new V(.83f, .82f, .859f), new V(.83f, 1.37f, .859f), .024f, copper, desk);
            Ball("Emerald glass", new V(.83f, 1.38f, .81f), new V(.39f, .156f, .201f), Mat("Jade lamp", "165344", .78f), desk);
            Lamp(new V(.756f, 1.28f, .744f), "ffcc85", 1.39f, 1.43f, desk);
            Lamp(new V(.012f, 1.02f, .5f), "72caff", .51f, .84f, desk);
        }
    }
}
