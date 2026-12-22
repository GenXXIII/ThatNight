using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        // Standalone 2014-style modern Investigation Department HQ inside a lush wooded, fenced campus.
        // Zero neighboring buildings — 100% focus on the main HQ & its natural surroundings matching the reference image.
        // Coordinates are unified in d.office space (Exterior ground Y = -0.63; Interior office floor Y = 0.0).
        static void CityFront()
        {
            EnsureUrbanAssets();
            var prevGroup = group;
            var hqRoot = Group("Phnom Penh  |  Investigation Department", V.zero, prevGroup);
            group = hqRoot;

            const float G = -0.63f;

            BuildCampusGrounds(hqRoot, G);
            BuildModern2014Headquarters(hqRoot, G);
            BuildSecurityFenceAndGate(hqRoot, G);
            BuildMonumentAndFlag(hqRoot, G);
            BuildWoodlandLandscaping(hqRoot, G);

            group = prevGroup;
        }

        static void BuildCampusGrounds(Transform root, float g)
        {
            var grounds = Group("Campus grounds and entrance drive", V.zero, root);

            // Broad green woodland ground extending cleanly to the horizon on all sides
            Box("Woodland ground plane", new V(0f, g - .28f, 0f), new V(260f, .36f, 260f), urban.lawn, false, grounds);

            // Weathered tarmac entrance drive, arrival forecourt & left staff parking lot (matches reference!)
            Box("Forecourt asphalt", new V(1.5f, g - .05f, -21.8f), new V(44f, .10f, 15.5f), urban.asphalt, false, grounds);
            Box("Left staff parking lot", new V(-18.5f, g - .05f, -22.2f), new V(22f, .10f, 14.5f), urban.asphalt, false, grounds);
            Box("East arrival loop", new V(20.5f, g - .05f, -22.5f), new V(14f, .10f, 14.0f), urban.asphalt, false, grounds);
            // Quiet outer access road running past the security gate (no highway stripes, natural weathered asphalt!)
            Box("Outer campus access road", new V(0f, g - .05f, -38.8f), new V(180f, .10f, 12.2f), urban.asphalt, false, grounds);

            // Concrete pedestrian plaza & walkways framing the modern glass HQ
            Box("Lobby arrival plaza", new V(11.8f, g + .04f, -18.2f), new V(15.2f, .10f, 6.6f), urban.paver, false, grounds);
            Box("Front building apron", new V(-6.5f, g + .035f, -16.1f), new V(27.5f, .09f, 2.0f), urban.paver, false, grounds);
            Box("West perimeter walk", new V(-20.4f, g + .035f, -5.8f), new V(1.9f, .09f, 21.8f), urban.paver, false, grounds);
            Box("East perimeter walk", new V(18.8f, g + .035f, -5.8f), new V(2.4f, .09f, 21.8f), urban.paver, false, grounds);

            // Curbed manicured green lawn strip in front of the glass curtain wall (where the 3 courtyard trees grow!)
            Box("Front lawn bed", new V(-7.6f, g + .06f, -19.2f), new V(25.2f, .12f, 4.2f), urban.lawn, false, grounds);
            Box("Front lawn curb S", new V(-7.6f, g + .08f, -21.32f), new V(25.5f, .16f, .24f), urban.curb, false, grounds);
            Box("Front lawn curb E", new V(5.05f, g + .08f, -19.2f), new V(.24f, .16f, 4.45f), urban.curb, false, grounds);
            Box("Front lawn curb W", new V(-20.25f, g + .08f, -19.2f), new V(.24f, .16f, 4.45f), urban.curb, false, grounds);

            // Outer front-left grass verge & curbed entry sidewalk (where the stone monument sign stands!)
            Box("Outer verge lawn W", new V(-22.5f, g + .05f, -30.9f), new V(38.0f, .10f, 3.8f), urban.lawn, false, grounds);
            Box("Outer verge curb W-S", new V(-22.5f, g + .07f, -32.82f), new V(38.2f, .16f, .24f), urban.curb, false, grounds);
            Box("Outer verge curb W-E", new V(-3.4f, g + .07f, -30.9f), new V(.24f, .16f, 4.0f), urban.curb, false, grounds);

            // Sweeping concrete driveway threshold & cast-iron storm-drain trench grate across the open gate!
            Box("Gate concrete apron", new V(3.8f, g + .018f, -31.8f), new V(14.6f, .06f, 6.2f), urban.paver, false, grounds);
            Box("Driveway drain grate", new V(2.2f, g + .050f, -31.4f), new V(8.6f, .02f, 1.35f), urban.drainGrate, false, grounds);
            Box("Driveway curb L", new V(-3.35f, g + .08f, -31.6f), new V(.28f, .16f, 5.4f), urban.curb, false, grounds);
            Box("Driveway curb R", new V(11.1f, g + .08f, -31.6f), new V(.28f, .16f, 5.4f), urban.curb, false, grounds);

            // Outer concrete sidewalk flanking the quiet access road
            Box("Access sidewalk N", new V(-24f, g + .05f, -33.6f), new V(42f, .10f, 1.7f), urban.paver, false, grounds);
            Box("Access sidewalk E", new V(27f, g + .05f, -33.6f), new V(32f, .10f, 1.7f), urban.paver, false, grounds);

            // Subtle white parking bay lines & concrete wheel stops in left staff parking area
            for (int i = 0; i < 6; i++)
            {
                float px = -24.5f + i * 3.0f;
                Box("Parking line", new V(px, g + .012f, -24.6f), new V(.10f, .012f, 4.9f), urban.whiteTrim, false, grounds);
                if (i < 5) Box("Wheel stop", new V(px + 1.5f, g + .07f, -22.3f), new V(1.68f, .12f, .18f), urban.curb, false, grounds);
            }
        }

        static void BuildModern2014Headquarters(Transform root, float g)
        {
            var hq = Group("Modern 2014 HQ Building", V.zero, root);

            // Footprint: X: [-19.5, +17.5] (37m wide), Z: [-15.5, +4.0] (19.5m deep).
            // Ground-floor interior office occupies X: [-7, +7], Z: [-4.25, +4.05], Y: [0, 3.5].

            // 1. Continuous concrete foundation plinth under the entire 2014 HQ (nothing protrudes outside at rear!)
            Box("HQ foundation slab", new V(-1.0f, g + .295f, -5.75f), new V(37.0f, .59f, 19.5f), urban.precastDark, false, hq);

            // 2. Ground-Floor Horizontally-Scored Precast Stone Plinth (X: [-19.5, +6.0], Front Z = -15.5)
            float gfTop = 3.58f;
            float gfH = gfTop - g;
            float gfMidY = (gfTop + g) * 0.5f;

            Box("GF top lintel", new V(-6.75f, 3.24f, -15.5f), new V(25.6f, .72f, .56f), urban.precast, false, hq);
            Box("GF lower apron", new V(-6.75f, g + .40f, -15.5f), new V(25.6f, .80f, .56f), urban.precast, false, hq);
            Box("GF interior room wall", new V(-6.75f, gfMidY, -13.1f), new V(25.0f, gfH, .22f), urban.interiorWall, false, hq);
            Box("GF interior ceiling", new V(-6.75f, 3.20f, -14.2f), new V(25.0f, .14f, 2.2f), urban.interiorSlab, false, hq);
            for (int i = 0; i <= 5; i++)
            {
                float px = -19.2f + i * 5.02f;
                Box("GF stone pier", new V(px, gfMidY, -15.55f), new V(1.68f, gfH, .66f), urban.precast, false, hq);
                if (i < 5)
                {
                    float wx = px + 2.51f;
                    Box("GF interior light", new V(wx, 3.06f, -14.4f), new V(1.8f, .06f, .36f), urban.coolLight, false, hq);
                    Box("GF glass bay", new V(wx, 1.56f, -15.20f), new V(3.40f, 2.48f, .06f), urban.curtainGlass, false, hq);
                    Box("GF mullion L", new V(wx - .85f, 1.56f, -15.26f), new V(.07f, 2.52f, .14f), urban.fasciaDark, false, hq);
                    Box("GF mullion C", new V(wx, 1.56f, -15.26f), new V(.07f, 2.52f, .14f), urban.fasciaDark, false, hq);
                    Box("GF mullion R", new V(wx + .85f, 1.56f, -15.26f), new V(.07f, 2.52f, .14f), urban.fasciaDark, false, hq);
                    Box("GF transom", new V(wx, 2.26f, -15.26f), new V(3.44f, .08f, .14f), urban.fasciaDark, false, hq);
                }
            }

            // 3. 2014 Translucent Blue-Teal Glass Curtain Wall with REAL Lit 3D Interior Office Floors Behind!
            // Floor slabs + interior structural columns + rows of glowing 2014 office LED ceiling light panels!
            Box("Floor slab L2", new V(-1.0f, 3.58f, -5.75f), new V(37.0f, .28f, 19.4f), urban.interiorSlab, false, hq);
            Box("Floor slab L3", new V(-6.5f, 7.38f, -5.75f), new V(26.0f, .28f, 19.3f), urban.interiorSlab, false, hq);
            Box("Upper core ceiling", new V(-6.5f, 11.20f, -5.75f), new V(26.0f, .32f, 19.3f), urban.interiorSlab, false, hq);

            // Real recessed 3D interior office depth (visible cleanly through translucent curtain glass!)
            Box("Upper interior backwall", new V(-6.75f, 7.45f, -10.8f), new V(25.4f, 7.7f, .22f), urban.interiorWall, false, hq);
            for (int fl = 0; fl < 2; fl++)
            {
                float floorY = 3.72f + fl * 3.80f;
                float ceilY = 7.06f + fl * 3.80f;
                // Subtle interior office desk-height partitions & white structural columns
                for (int c = 0; c < 4; c++)
                {
                    float colX = -15.8f + c * 6.30f;
                    Box("Interior column", new V(colX, floorY + 1.75f, -13.5f), new V(.36f, 3.55f, .36f), urban.whiteTrim, false, hq);
                    Box("Interior cubicle wall", new V(colX + 2.4f, floorY + .68f, -12.7f), new V(2.4f, 1.32f, .10f), urban.precastDark, false, hq);
                }
                // Crisp 2014 recessed linear ceiling light grid glowing softly inside both upper floors!
                for (int b = 0; b < 8; b++)
                {
                    float lx = -18.0f + b * 3.20f;
                    Box("Office ceiling light front", new V(lx, ceilY, -14.15f), new V(1.65f, .06f, .44f), urban.coolLight, false, hq);
                    Box("Office ceiling light mid", new V(lx, ceilY, -12.35f), new V(1.65f, .06f, .44f), urban.coolLight, false, hq);
                }
            }

            // Translucent sky-reflecting blue-teal glass curtain wall + crisp 4-bay 2014 architectural mullion system
            Box("Front curtain glass", new V(-6.75f, 7.50f, -15.32f), new V(25.5f, 7.86f, .06f), urban.curtainGlass, false, hq);
            // 4 wide structural curtain-wall bays separated by deep charcoal structural piers (exact reference rhythm!)
            for (int b = 0; b <= 4; b++)
            {
                float bx = -19.5f + b * 6.375f;
                Box("Curtain major pier", new V(bx, 7.52f, -15.44f), new V(.24f, 7.98f, .34f), urban.fasciaDark, false, hq);
                if (b < 4)
                {
                    for (int s = 1; s <= 4; s++)
                    {
                        float sx = bx + s * (6.375f / 5f);
                        Box("Curtain fine mullion", new V(sx, 7.50f, -15.38f), new V(.05f, 7.86f, .14f), urban.fasciaDark, false, hq);
                    }
                }
            }
            // Horizontal architectural transoms & recessed floor-slab spandrels
            foreach (float ty in new[] { 3.62f, 4.62f, 6.26f, 7.38f, 8.38f, 10.04f, 11.30f })
            {
                bool spandrel = Mathf.Abs(ty - 7.38f) < .05f || Mathf.Abs(ty - 3.62f) < .05f;
                Box("Curtain transom", new V(-6.75f, ty, -15.41f), new V(25.6f, spandrel ? .36f : .075f, spandrel ? .24f : .14f), urban.fasciaDark, false, hq);
            }

            // 4. Dramatic Sweeping Cantilevered Sloped Roof & Deep Shaded Soffit (Iconic 2014 Reference Silhouette!)
            const float roofAngle = 6.20f;
            var roofPivot = Group("Sloped cantilevered roof", new V(-1.0f, 14.05f, -7.75f), hq);
            roofPivot.localEulerAngles = V.forward * roofAngle;
            // Broad dramatic overhang projecting ~4.2m past the front facade over the white atrium colonnade!
            Box("Roof shell slab", new V(0f, .24f, 0f), new V(38.6f, .48f, 24.4f), urban.whiteTrim, false, roofPivot);
            Box("Roof membrane", new V(0f, .50f, .20f), new V(38.0f, .08f, 23.6f), urban.precastDark, false, roofPivot);
            Box("Roof front fascia", new V(0f, .24f, -12.22f), new V(38.7f, .52f, .14f), urban.precast, false, roofPivot);
            Box("Roof soffit overhang", new V(0f, -.04f, -10.15f), new V(38.4f, .08f, 4.25f), urban.precast, false, roofPivot);
            // Dark charcoal upper frieze wedging smoothly above the level blue curtain-wall glass!
            Box("Upper dark frieze", new V(-5.9f, -1.05f, -7.80f), new V(26.6f, 2.15f, .44f), urban.fasciaDark, false, roofPivot);
            // Deep shaded recessed soffit panel directly above the white colonnade atrium
            Box("Atrium soffit shadow", new V(11.6f, -.06f, -9.8f), new V(12.2f, .14f, 4.9f), urban.precastDark, false, roofPivot);
            // Low-profile rooftop mechanical screen set well back so silhouette stays razor-clean
            Box("Roof mechanical screen", new V(-6.5f, .92f, 3.8f), new V(10.5f, 1.10f, 4.8f), urban.precastDark, false, roofPivot);

            // 5. Right-Side Recessed Double-Height Entrance Atrium, White Colonnade & Transparent Glass Lobby!
            // Bold right-end architectural white concrete wrap monolith connecting roof peak to ground
            Box("Right wrap monolith", new V(17.45f, 7.65f, -7.65f), new V(.94f, 16.8f, 24.2f), urban.whiteTrim, false, hq);
            // Signature tall vertical narrow slit window on right monolith return (exact reference detail!)
            Box("Right wall slit frame", new V(17.94f, 9.5f, -17.6f), new V(.10f, 10.2f, .92f), urban.fasciaDark, false, hq);
            Box("Right wall slit glass", new V(17.98f, 9.5f, -17.6f), new V(.08f, 9.8f, .58f), urban.darkGlass, false, hq);

            // Recessed dark atrium rear curtain wall + dark interior behind the colonnade
            Box("Atrium interior backing", new V(11.5f, 9.2f, -12.6f), new V(11.2f, 11.8f, .20f), urban.interiorWall, false, hq);
            Box("Atrium rear glass wall", new V(11.5f, 9.2f, -14.85f), new V(11.2f, 11.6f, .08f), urban.curtainGlass, false, hq);
            for (int c = 0; c <= 5; c++)
                Box("Atrium rear mullion", new V(6.1f + c * 2.16f, 9.2f, -14.95f), new V(.11f, 11.6f, .16f), urban.fasciaDark, false, hq);
            // Deep charcoal cheek wall separating main glass wing from recessed entrance atrium
            Box("Atrium west cheek", new V(6.05f, 8.8f, -16.4f), new V(.44f, 11.2f, 3.2f), urban.fasciaDark, false, hq);

            // Tall fluted light-stone stair tower pier flanking the right side of the atrium (X: [+13.8, +15.8])
            Box("Fluted stair pier", new V(14.95f, 9.05f, -16.85f), new V(2.05f, 11.8f, 2.25f), urban.precast, false, hq);
            for (int r = 0; r < 16; r++)
                Box("Pier horizontal groove", new V(14.95f, 4.1f + r * .68f, -17.99f), new V(2.08f, .055f, .06f), urban.precastDark, false, hq);

            // Mid-level projecting crisp white-gridded atrium curtain box (X: [+6.4, +13.6], Y: [3.95, 7.65])
            Box("Atrium box floor slab", new V(10.0f, 7.66f, -16.45f), new V(7.35f, .24f, 2.95f), urban.whiteTrim, false, hq);
            Box("Atrium box backing", new V(10.0f, 5.80f, -15.35f), new V(7.05f, 3.55f, .14f), urban.interiorWall, false, hq);
            Box("Atrium box glass front", new V(10.0f, 5.80f, -17.75f), new V(7.15f, 3.65f, .06f), urban.curtainGlass, false, hq);
            Box("Atrium box glass W", new V(6.42f, 5.80f, -16.55f), new V(.06f, 3.65f, 2.45f), urban.curtainGlass, false, hq);
            Box("Atrium box glass E", new V(13.58f, 5.80f, -16.55f), new V(.06f, 3.65f, 2.45f), urban.curtainGlass, false, hq);
            // Crisp fine white mullion grid on mid atrium box (exact reference detail!)
            for (int v = 0; v <= 7; v++)
                Box("Atrium grid V", new V(6.42f + v * 1.022f, 5.80f, -17.81f), new V(.068f, 3.72f, .11f), urban.whiteTrim, false, hq);
            for (int h = 0; h <= 4; h++)
                Box("Atrium grid H", new V(10.0f, 3.98f + h * .915f, -17.81f), new V(7.24f, .068f, .11f), urban.whiteTrim, false, hq);
            // 5 signature crisp glowing interior atrium ceiling lights shining brightly through the translucent white grid!
            for (int l = 0; l < 5; l++)
                Box("Atrium signature light", new V(7.35f + l * 1.32f, 5.18f, -16.85f), new V(.30f, .36f, .10f), urban.atriumLit, false, hq);

            // Upper Double-Height Crisp White Colonnade & Sky Terrace (Y: [7.78, 13.15])
            for (int c = 0; c < 5; c++)
            {
                float cx = 6.72f + c * 1.64f;
                Box("Colonnade column", new V(cx, 10.42f, -17.76f), new V(.23f, 5.35f, .23f), urban.whiteTrim, false, hq);
                Box("Colonnade rafter", new V(cx, 13.12f, -16.45f), new V(.18f, .22f, 3.05f), urban.whiteTrim, false, hq);
            }
            Box("Colonnade front beam", new V(10.0f, 13.12f, -17.78f), new V(7.40f, .26f, .30f), urban.whiteTrim, false, hq);
            Box("Colonnade mid tie", new V(10.0f, 10.65f, -17.74f), new V(7.15f, .08f, .09f), urban.whiteTrim, false, hq);
            Box("Sky terrace handrail", new V(10.0f, 8.76f, -17.82f), new V(7.24f, .07f, .08f), urban.whiteTrim, false, hq);
            Box("Sky terrace glass", new V(10.0f, 8.26f, -17.80f), new V(7.10f, .92f, .05f), urban.lobbyGlass, false, hq);

            // Ground-Floor Cantilevered Entrance Canopy & Open Transparent Glass Lobby (X: [+5.2, +19.1])
            Box("Lobby canopy roof", new V(12.15f, 3.74f, -17.75f), new V(14.1f, .54f, 4.85f), urban.whiteTrim, false, hq);
            Box("Lobby canopy shadow", new V(12.15f, 3.44f, -20.12f), new V(14.15f, .08f, .14f), urban.fasciaDark, false, hq);
            for (int j = 0; j < 8; j++)
                Box("Canopy panel seam", new V(5.5f + j * 1.92f, 3.74f, -20.19f), new V(.03f, .54f, .04f), urban.precastDark, false, hq);
            // Sleek white architectural portal return framing the right side of the entrance canopy (matches reference!)
            Box("Canopy portal pier F", new V(18.65f, 1.44f, -19.85f), new V(.54f, 4.18f, .54f), urban.whiteTrim, false, hq);
            Box("Canopy portal pier M", new V(18.65f, 1.44f, -17.20f), new V(.54f, 4.18f, .54f), urban.whiteTrim, false, hq);
            Box("Canopy portal glass", new V(18.65f, 1.44f, -18.52f), new V(.06f, 4.05f, 2.15f), urban.lobbyGlass, false, hq);
            Box("Canopy column L", new V(5.65f, 1.44f, -19.75f), new V(.28f, 4.18f, .28f), urban.whiteTrim, false, hq);

            // Bright modern interior lobby visible right through the transparent glass entrance walls!
            Box("Lobby terrazzo floor", new V(11.8f, g + .14f, -15.6f), new V(12.4f, .24f, 6.6f), urban.paver, false, hq);
            Box("Lobby back wall", new V(11.8f, 1.60f, -12.6f), new V(12.0f, 4.1f, .22f), urban.precast, false, hq);
            Box("Lobby reception desk", new V(11.6f, g + .62f, -14.2f), new V(4.8f, 1.05f, .92f), oak, false, hq);
            Box("Lobby desk marble", new V(11.6f, g + 1.16f, -14.2f), new V(4.96f, .08f, 1.04f), urban.whiteTrim, false, hq);
            Box("Lobby interior light A", new V(9.2f, 3.24f, -15.4f), new V(2.8f, .07f, 1.6f), urban.atriumLit, false, hq);
            Box("Lobby interior light B", new V(14.0f, 3.24f, -15.4f), new V(2.8f, .07f, 1.6f), urban.atriumLit, false, hq);
            // Transparent floor-to-ceiling entrance glazing + aluminum framing + double automatic doors
            Box("Vestibule glass L", new V(7.9f, 1.42f, -18.45f), new V(3.7f, 4.02f, .06f), urban.lobbyGlass, false, hq);
            Box("Vestibule glass R", new V(15.1f, 1.42f, -18.45f), new V(3.9f, 4.02f, .06f), urban.lobbyGlass, false, hq);
            Box("Vestibule transom", new V(11.45f, 2.86f, -18.45f), new V(3.4f, 1.14f, .06f), urban.lobbyGlass, false, hq);
            foreach (float mx in new[] { 6.05f, 7.90f, 9.75f, 11.45f, 13.15f, 15.10f, 17.05f })
                Box("Lobby frame V", new V(mx, 1.42f, -18.48f), new V(.085f, 4.08f, .15f), urban.fasciaDark, false, hq);
            Box("Lobby door header", new V(11.55f, 2.28f, -18.50f), new V(11.1f, .095f, .16f), urban.fasciaDark, false, hq);
            foreach (int s in new[] { -1, 1 })
                Rod("Door handle", new V(11.45f + s * .14f, .35f, -18.62f), new V(11.45f + s * .14f, 1.15f, -18.62f), .035f, urban.chrome, hq);
            for (int dIdx = 0; dIdx < 4; dIdx++)
                Drum("Canopy downlight", new V(7.4f + dIdx * 2.9f, 3.45f, -19.35f), .24f, .04f, urban.warmLight, hq);
            var lobbyLamp = Lamp(new V(11.5f, 2.95f, -18.9f), "ffebd0", 1.65f, 9.5f, hq);
            lobbyLamp.renderMode = LightRenderMode.ForceVertex;

            // 6. West End Elevation (X = -19.5) — Solid Precast End Wall with Recessed Office Ribbon Windows
            Box("West end wall", new V(-19.55f, 5.75f, -5.75f), new V(.46f, 12.80f, 19.6f), urban.precast, false, hq);
            for (int f = 1; f <= 2; f++)
            {
                float wy = 1.65f + f * 3.75f;
                Box("West window strip", new V(-19.76f, wy, -6.2f), new V(.06f, 2.05f, 14.4f), urban.darkGlass, false, hq);
                for (int k = 0; k <= 5; k++)
                    Box("West mullion", new V(-19.79f, wy, -13.4f + k * 2.88f), new V(.10f, 2.12f, .12f), urban.fasciaDark, false, hq);
            }

            // 7. Rear Facade (Z = +4.0) — Sleek Continuous 2014 Exterior Wall with Panoramic Indoor Windows!
            // Ground floor: solid stone wings on far West/East + panoramic translucent glass windows for Manager Office & Indoor Coffee Lounge!
            Box("Rear wing West solid", new V(-15.55f, 5.80f, 4.02f), new V(7.95f, 12.90f, .42f), urban.precast, false, hq);
            Box("Rear wing East solid", new V(14.70f, 7.50f, 4.02f), new V(5.65f, 16.30f, .42f), urban.precast, false, hq);
            // Continuous ground-floor rear window wall spanning X: [-11.6, +11.9] behind Manager Office, Hallway & Indoor Coffee Lounge
            Box("Rear GF kneewall", new V(.15f, .06f, 4.02f), new V(23.6f, 1.40f, .40f), urban.precast, false, hq);
            Box("Rear GF lintel", new V(.15f, 3.38f, 4.02f), new V(23.6f, .44f, .42f), urban.precast, false, hq);
            Box("Rear GF panoramic glass", new V(.15f, 1.98f, 4.02f), new V(23.5f, 2.44f, .06f), urban.lobbyGlass, false, hq);
            Box("Rear GF transom", new V(.15f, 2.66f, 4.02f), new V(23.6f, .08f, .16f), urban.fasciaDark, false, hq);
            for (int m = 0; m <= 10; m++)
            {
                float mx = -11.6f + m * 2.35f;
                Box("Rear GF mullion", new V(mx, 1.98f, 4.02f), new V(.10f, 2.52f, .18f), urban.fasciaDark, false, hq);
            }
            // Side wing rear windows on far West & East piers
            for (int fl = 1; fl < 3; fl++)
            {
                float fy = 1.72f + fl * 3.72f;
                Box("Rear West upper window", new V(-15.5f, fy, 4.24f), new V(5.2f, 2.15f, .08f), urban.darkGlass, false, hq);
                Box("Rear East upper window", new V(14.6f, fy, 4.24f), new V(3.6f, 2.15f, .08f), urban.darkGlass, false, hq);
            }
            // 2nd & 3rd floor rear curtain wall spanning cleanly across the full center rear elevation
            Box("Rear upper curtain glass", new V(.15f, 8.25f, 4.06f), new V(23.6f, 9.4f, .08f), urban.darkGlass, false, hq);
            for (int m = -5; m <= 5; m++)
                Box("Rear upper mullion", new V(.15f + m * 2.35f, 8.25f, 4.16f), new V(.12f, 9.4f, .22f), urban.fasciaDark, false, hq);
            foreach (float ty in new[] { 3.65f, 7.38f, 11.20f })
                Box("Rear upper spandrel", new V(.15f, ty, 4.18f), new V(23.8f, .34f, .28f), urban.fasciaDark, false, hq);
        }

        static void BuildSecurityFenceAndGate(Transform root, float g)
        {
            var perimeter = Group("Security perimeter fence and gate", V.zero, root);
            const float fenceZ = -28.8f;

            void FenceSegment(float x0, float x1, float z, bool rotate90 = false)
            {
                float len = Mathf.Abs(x1 - x0);
                float mid = (x0 + x1) * 0.5f;
                V center = rotate90 ? new V(z, g, mid) : new V(mid, g, z);
                var seg = Group("Fence bay", center, perimeter);
                if (rotate90) seg.localEulerAngles = V.up * 90f;
                Box("Curb base", new V(0f, .11f, 0f), new V(len, .22f, .24f), urban.curb, false, seg);
                Box("Top rail", new V(0f, 1.56f, 0f), new V(len, .055f, .055f), urban.ironFence, false, seg);
                Box("Mid rail", new V(0f, 1.28f, 0f), new V(len, .04f, .045f), urban.ironFence, false, seg);
                Box("Low rail", new V(0f, .32f, 0f), new V(len, .045f, .045f), urban.ironFence, false, seg);
                int pickets = Mathf.Max(6, Mathf.RoundToInt(len / 0.21f));
                for (int p = 1; p < pickets; p++)
                {
                    float px = Mathf.Lerp(-len * 0.5f, len * 0.5f, p / (float)pickets);
                    Box("Picket", new V(px, .95f, 0f), new V(.028f, 1.32f, .028f), urban.ironFence, false, seg);
                }
            }

            void StonePillar(V pos, float height = 1.76f, float size = .42f)
            {
                Box("Fence pillar", pos + V.up * (height * 0.5f), new V(size, height, size), urban.precast, false, perimeter);
                Box("Pillar cap", pos + V.up * (height + .04f), new V(size + .08f, .08f, size + .08f), urban.whiteTrim, false, perimeter);
            }

            // Front-left wrought-iron security fence with concrete pillars (matches reference foreground!)
            float[] leftPosts = { -37.0f, -33.2f, -29.4f, -25.6f, -21.8f, -18.0f, -14.2f, -10.4f, -6.7f, -3.1f };
            for (int i = 0; i < leftPosts.Length; i++)
            {
                StonePillar(new V(leftPosts[i], g, fenceZ), i == leftPosts.Length - 1 ? 1.88f : 1.76f, i == leftPosts.Length - 1 ? .46f : .42f);
                if (i + 1 < leftPosts.Length) FenceSegment(leftPosts[i] + .21f, leftPosts[i + 1] - .21f, fenceZ);
            }

            // Front-right wrought-iron security fence
            float[] rightPosts = { 10.9f, 14.6f, 18.4f, 22.2f, 26.0f, 29.8f, 33.6f, 37.2f };
            for (int i = 0; i < rightPosts.Length; i++)
            {
                StonePillar(new V(rightPosts[i], g, fenceZ), i == 0 ? 1.88f : 1.76f, i == 0 ? .46f : .42f);
                if (i + 1 < rightPosts.Length) FenceSegment(rightPosts[i] + .21f, rightPosts[i + 1] - .21f, fenceZ);
            }

            // Open double-leaf wrought-iron vehicle security gate (clean open driveway view!)
            void GateLeaf(V hingePos, float yaw, float width)
            {
                var leaf = Group("Open security gate leaf", hingePos, perimeter);
                leaf.localEulerAngles = V.up * yaw;
                Box("Gate frame top", new V(width * .5f, 1.60f, 0f), new V(width, .07f, .06f), urban.ironFence, false, leaf);
                Box("Gate frame mid", new V(width * .5f, 1.30f, 0f), new V(width, .045f, .05f), urban.ironFence, false, leaf);
                Box("Gate frame bot", new V(width * .5f, .22f, 0f), new V(width, .07f, .06f), urban.ironFence, false, leaf);
                Box("Gate stile near", new V(.04f, .91f, 0f), new V(.08f, 1.44f, .07f), urban.ironFence, false, leaf);
                Box("Gate stile far", new V(width - .04f, .91f, 0f), new V(.08f, 1.44f, .07f), urban.ironFence, false, leaf);
                int bars = Mathf.RoundToInt(width / 0.19f);
                for (int b = 1; b < bars; b++)
                    Box("Gate bar", new V(b * (width / bars), .91f, 0f), new V(.03f, 1.38f, .03f), urban.ironFence, false, leaf);
            }
            GateLeaf(new V(-2.85f, g, fenceZ + .14f), -12f, 3.85f);
            GateLeaf(new V(10.65f, g, fenceZ + .14f), -104f, 3.85f);

            // Foreground right dark wrought-iron gate post & wing framing bottom-right corner (exact reference accent!)
            StonePillar(new V(10.9f, g, -33.2f), 1.80f, .44f);
            FenceSegment(-33.0f, fenceZ - .22f, 10.9f, true);

            // Side compound security perimeter fences running cleanly into the surrounding woods
            foreach (float sx in new[] { -37.0f, 37.2f })
            {
                for (int i = 0; i < 9; i++)
                {
                    float z0 = -28.8f + i * 4.8f;
                    float z1 = z0 + 4.8f;
                    StonePillar(new V(sx, g, z1), 1.80f, .42f);
                    FenceSegment(z0 + .21f, z1 - .21f, sx, true);
                }
            }
        }

        static void BuildMonumentAndFlag(Transform root, float g)
        {
            var front = Group("Monument sign and flagpole", V.zero, root);

            // 1. Architectural Concrete Monument Sign on Front-Left Grass Verge (matches reference!)
            var mon = Group("Investigation monument sign", new V(-11.4f, g, -30.7f), front);
            mon.localEulerAngles = V.up * 10f;
            Box("Monument plinth", new V(0f, .14f, 0f), new V(4.05f, .28f, .86f), urban.curb, false, mon);
            Box("Monument monolith", new V(0f, 1.04f, 0f), new V(3.74f, 1.58f, .54f), urban.precast, false, mon);
            Box("Monument cap", new V(0f, 1.86f, 0f), new V(3.88f, .09f, .64f), urban.whiteTrim, false, mon);
            Box("Monument bevel", new V(0f, 1.08f, -.26f), new V(3.48f, 1.26f, .06f), urban.fasciaDark, false, mon);
            Print("Sign_InvestigationDept", new V(0f, 1.08f, -.305f), 3.38f, 1.14f, 0f, mon, .24f);
            foreach (int s in new[] { -1, 1 })
                Box("Monument uplight", new V(s * 1.12f, .10f, -.62f), new V(.20f, .11f, .16f), urban.ironFence, false, mon);

            // 2. Discreet modern 2014 security access pedestal beside the open left gate (no bulky booth blocking the facade!)
            V ped = new V(-4.2f, g, -27.2f);
            Box("Security pedestal", ped + V.up * .62f, new V(.28f, 1.24f, .28f), urban.fasciaDark, false, front);
            Box("Card reader plate", ped + new V(0f, 1.04f, -.15f), new V(.16f, .24f, .03f), urban.chrome, false, front);
            Box("Status LED", ped + new V(0f, 1.12f, -.17f), new V(.05f, .02f, .02f), urban.coolLight, false, front);

            // 3. Cambodian National Flagpole on the crisp right entrance lawn (clear of the white atrium!)
            V flagBase = new V(20.6f, g, -20.8f);
            Drum("Flag plinth base", flagBase + V.up * .20f, 1.12f, .40f, urban.precast, front);
            Drum("Flag plinth cap", flagBase + V.up * .42f, .90f, .08f, urban.whiteTrim, front);
            Drum("Flagpole", flagBase + V.up * 5.0f, .09f, 9.6f, urban.chrome, front);
            Ball("Pole finial", flagBase + V.up * 9.88f, V.one * .18f, brass, front);
            Print("Flag_Cambodia", flagBase + new V(1.38f, 8.75f, -.02f), 2.68f, 1.68f, 0f, front, .14f);

            // Modern low architectural path bollards lining the entrance plaza
            foreach (float bx in new[] { 5.2f, 8.8f, 15.8f, 19.2f })
                BuildCampusBollardLight(front, new V(bx, g + .08f, -21.1f));
        }

        static void BuildWoodlandLandscaping(Transform root, float g)
        {
            var life = Group("Woodland trees and hedges", V.zero, root);

            // 1. Three Signature Courtyard Trees in Front of the Glass Curtain Wall (exact reference spacing!)
            plants.SpawnRealisticTree(life, "Street canopy", new V(-15.0f, g + .04f, -19.0f), 8.6f, 34f, false);
            plants.SpawnRealisticTree(life, "Courtyard tree center", new V(-8.3f, g + .04f, -19.3f), 10.2f, 148f, false);
            plants.SpawnRealisticTree(life, "Courtyard tree east", new V(-1.2f, g + .04f, -18.9f), 9.6f, 265f, false);

            // 2. Dense, Lush Multi-Layered Woodland Framing Left, Right & Behind the Standalone HQ (ZERO other buildings!)
            (float x, float z, float h, float yaw)[] woodland =
            {
                // Left woodland edge (framing left of HQ & foreground left like the reference photo!)
                (-23.2f, -19.5f, 11.2f, 18f),  (-26.8f, -25.2f, 13.8f, 95f),  (-31.2f, -17.0f, 15.8f, 162f),
                (-24.8f,  -8.5f, 14.5f, 215f), (-29.8f,  -1.5f, 16.5f, 310f), (-25.5f, -31.6f, 12.2f, 45f),
                (-34.2f, -28.8f, 15.4f, 122f), (-38.8f, -20.5f, 17.5f, 204f), (-42.0f, -10.0f, 18.2f, 76f),
                (-36.0f,  -6.5f, 16.0f, 288f), (-45.0f, -26.5f, 16.8f, 15f),  (-32.5f, -35.5f, 13.5f, 180f),
                (-22.5f,   7.0f, 14.2f, 240f), (-29.5f,   9.5f, 16.4f, 88f),  (-38.0f,   5.5f, 17.8f, 312f),
                (-46.0f,   4.0f, 18.5f, 140f), (-52.0f, -14.0f, 19.0f, 52f),  (-21.6f, -26.8f,  9.2f, 275f),

                // Right woodland edge (tall layered evergreen/tropical tree cluster matching right side of reference!)
                (24.0f,  -15.2f, 12.6f, 64f),  (27.2f,  -10.5f, 15.6f, 188f), (24.5f,   -3.5f, 14.8f, 290f),
                (30.2f,  -19.2f, 16.4f, 112f), (29.0f,  -26.4f, 13.8f, 232f), (34.2f,  -11.5f, 17.6f, 15f),
                (36.5f,  -21.5f, 16.8f, 94f),  (41.5f,  -15.0f, 18.5f, 224f), (33.0f,   -2.5f, 17.2f, 305f),
                (40.0f,   -4.5f, 18.8f, 48f),  (46.0f,  -24.0f, 17.5f, 164f), (26.2f,  -30.8f, 11.8f, 142f),
                (35.5f,  -30.5f, 14.4f, 265f), (21.5f,    6.8f, 14.0f, 75f),  (28.5f,    8.5f, 16.5f, 198f),
                (37.5f,    6.2f, 18.0f, 120f), (47.5f,   -8.5f, 19.2f, 32f),  (52.0f,  -18.5f, 18.6f, 278f),
            };
            foreach (var t in woodland)
                plants.SpawnRealisticTree(life, "Campus woodland tree", new V(t.x, g, t.z), t.h, t.yaw, false);

            // Layered mid-story trees & dense woodland understory filling gaps between tall tree trunks
            (float x, float z, float h, float s)[] understory =
            {
                (-25.5f, -21.0f, 6.2f, 2.2f), (-29.5f, -26.5f, 6.8f, 2.5f), (-35.0f, -18.5f, 7.2f, 2.8f),
                (-28.0f, -12.0f, 6.5f, 2.4f), (-38.0f, -28.0f, 7.0f, 2.7f), (-24.0f,  -4.0f, 6.4f, 2.3f),
                (25.0f,  -18.5f, 6.4f, 2.3f), (29.0f,  -14.0f, 7.0f, 2.6f), (33.5f,  -22.5f, 6.8f, 2.7f),
                (28.0f,  -28.5f, 6.2f, 2.4f), (38.0f,  -17.0f, 7.5f, 2.9f), (26.5f,   -6.5f, 6.6f, 2.5f),
                (35.0f,   -8.0f, 7.2f, 2.8f), (42.0f,  -26.0f, 7.4f, 2.8f), (-42.0f, -16.0f, 7.5f, 2.9f),
            };
            for (int i = 0; i < understory.Length; i++)
            {
                var u = understory[i];
                plants.SpawnRealisticTree(life, "Woodland understory tree", new V(u.x, g - .35f, u.z), u.h, (i * 83f) % 360f, false);
                plants.SpawnShrub(life, "Woodland brush", new V(u.x + ((i % 2 == 0) ? 1.4f : -1.4f), g, u.z - 1.2f), u.s, (i * 119f) % 360f);
            }

            // 3. Organic Sculpted Hedges & Shrubs (zero blocky green cubes!)
            BuildOrganicHedge(life, new V(-18.8f, g + .04f, -16.25f), new V(3.8f, g + .04f, -16.25f), 13, .62f);
            BuildOrganicHedge(life, new V(-16.5f, g + .05f, -30.5f), new V(-13.6f, g + .05f, -30.5f), 3, .55f);
            BuildOrganicHedge(life, new V(-9.1f,  g + .05f, -30.5f), new V(-6.4f,  g + .05f, -30.5f), 3, .52f);
            BuildOrganicHedge(life, new V(-20.2f, g + .05f, -20.5f), new V(2.4f,   g + .05f, -20.5f), 8, .44f);
            foreach (float px in new[] { 5.0f, 17.8f })
                Plant(new V(px, g + .10f, -19.8f), 1.25f);
        }
    }
}
