using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    public static partial class CharacterArtBuilder
    {
        public static WeddingGuest BuddhistMonk(Transform root, string name)
        {
            var monk = root.gameObject.AddComponent<WeddingGuest>();
            monk.displayName = name;
            monk.role = "Venerable Monk";
            monk.greeting = "May the Triple Gem bless this auspicious union with peace, harmony, and long life.";
            monk.weddingAnswer = "The morning blessing chant brings merit and protection to this couple and their ancestors.";
            monk.helpAnswer = "Walk the middle path, speak with kindness, and always care for one another.";

            var robe = Group("Monk Robes", root, Vector3.zero);
            Part("Robe Torso", robe, new Vector3(0f, 1.20f, 0f), new Vector3(0.38f, 0.35f, 0.28f), SaffronMonkRobe);
            Part("Bare Right Shoulder", robe, new Vector3(0.18f, 1.45f, 0f), new Vector3(0.12f, 0.15f, 0.12f), SkinTan);
            Part("Lower Robe", robe, new Vector3(0f, 0.65f, 0f), new Vector3(0.40f, 0.58f, 0.32f), SaffronMonkRobe);
            var fan = Part("Chanting Fan Handle", robe, new Vector3(-0.08f, 1.05f, 0.22f), new Vector3(0.02f, 0.32f, 0.02f), GoldJewelry, PrimitiveType.Cylinder);
            Part("Fan Palm Face", fan, new Vector3(0f, 0.22f, 0f), new Vector3(0.24f, 0.24f, 0.015f), KhmerCrimsonSilk, PrimitiveType.Cylinder);
            Merge(robe);

            Limb("Left Leg", root, new Vector3(-0.09f, 0.75f, 0f), SaffronMonkRobe, SkinTan, TraditionalSandal, true);
            Limb("Right Leg", root, new Vector3(0.09f, 0.75f, 0f), SaffronMonkRobe, SkinTan, TraditionalSandal, true);
            monk.leftArm = Limb("Left Arm", root, new Vector3(-0.24f, 1.40f, 0f), SaffronMonkRobe, SkinTan, TraditionalSandal, false);
            monk.rightArm = Limb("Right Arm", root, new Vector3(0.24f, 1.40f, 0f), SkinTan, SkinTan, TraditionalSandal, false);

            var head = Group("Head", root, new Vector3(0f, 1.56f, 0f));
            monk.head = head;
            Part("Neck", head, new Vector3(0f, -0.055f, 0f), new Vector3(0.11f, 0.10f, 0.11f), SkinTan);
            Part("Shaved Head", head, new Vector3(0f, 0.12f, 0.015f), new Vector3(0.23f, 0.30f, 0.23f), ShavedHead, PrimitiveType.Sphere);
            Part("Serene Face", head, new Vector3(0f, 0.11f, 0.13f), new Vector3(0.038f, 0.06f, 0.04f), SkinTan, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Ear", head, new Vector3(side * 0.12f, 0.11f, 0f), new Vector3(0.045f, 0.085f, 0.038f), SkinTan, PrimitiveType.Sphere);
                Part("Eye", head, new Vector3(side * 0.045f, 0.14f, 0.118f), new Vector3(0.024f, 0.010f, 0.012f), DarkHair, PrimitiveType.Sphere);
            }
            Merge(head);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.76f; col.radius = 0.28f; col.center = Vector3.up * 0.88f;
            return monk;
        }

        public static WeddingGuest KhmerAchar(Transform root, string name)
        {
            var achar = root.gameObject.AddComponent<WeddingGuest>();
            achar.displayName = name;
            achar.role = "Achar (Master of Ceremonies)";
            achar.greeting = "Everything is prepared according to ancient Khmer custom. The auspicious hour has arrived.";
            achar.weddingAnswer = "We shall begin with Gaat Sah (haircutting), followed by Sompeas Ptem (wrist-tying).";
            achar.helpAnswer = "Ensure the fruit offerings and betel trays are placed respectfully on the woven mats.";

            var suit = Group("Achar White Ceremonial Suit", root, Vector3.zero);
            Part("White Formal Jacket", suit, new Vector3(0f, 1.24f, 0f), new Vector3(0.40f, 0.32f, 0.25f), AcharWhiteCeremonial);
            Part("White Waist", suit, new Vector3(0f, 0.90f, 0f), new Vector3(0.34f, 0.18f, 0.23f), AcharWhiteCeremonial);
            var scarf = Part("White Ceremonial Scarf", suit, new Vector3(0f, 1.35f, 0.08f), new Vector3(0.24f, 0.32f, 0.06f), AcharWhiteCeremonial, PrimitiveType.Cube);
            scarf.localEulerAngles = new Vector3(0f, 0f, 5f);
            var tray = Part("Offering Bowl", suit, new Vector3(0f, 1.05f, 0.25f), new Vector3(0.22f, 0.08f, 0.22f), GoldJewelry, PrimitiveType.Cylinder);
            Part("Flower Petals", tray, new Vector3(0f, 0.05f, 0f), new Vector3(0.18f, 0.04f, 0.18f), JasmineFlower, PrimitiveType.Sphere);
            Merge(suit);

            Limb("Left Leg", root, new Vector3(-0.10f, 0.82f, 0f), AcharWhiteCeremonial, AcharWhiteCeremonial, TraditionalSandal, true);
            Limb("Right Leg", root, new Vector3(0.10f, 0.82f, 0f), AcharWhiteCeremonial, AcharWhiteCeremonial, TraditionalSandal, true);
            achar.leftArm = Limb("Left Arm", root, new Vector3(-0.25f, 1.44f, 0f), AcharWhiteCeremonial, SkinElder, TraditionalSandal, false);
            achar.rightArm = Limb("Right Arm", root, new Vector3(0.25f, 1.44f, 0f), AcharWhiteCeremonial, SkinElder, TraditionalSandal, false);

            var head = Group("Head", root, new Vector3(0f, 1.58f, 0f));
            achar.head = head;
            Part("Neck", head, new Vector3(0f, -0.055f, 0f), new Vector3(0.11f, 0.09f, 0.11f), SkinElder);
            Part("Face", head, new Vector3(0f, 0.11f, 0.015f), new Vector3(0.22f, 0.28f, 0.23f), SkinElder, PrimitiveType.Sphere);
            Part("Gray Hair", head, new Vector3(0f, 0.21f, -0.01f), new Vector3(0.23f, 0.15f, 0.23f), GrayHair, PrimitiveType.Sphere);
            Part("Nose", head, new Vector3(0f, 0.10f, 0.13f), new Vector3(0.04f, 0.06f, 0.04f), SkinElder, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Ear", head, new Vector3(side * 0.12f, 0.11f, 0f), new Vector3(0.04f, 0.075f, 0.035f), SkinElder, PrimitiveType.Sphere);
                Part("Eye", head, new Vector3(side * 0.045f, 0.14f, 0.118f), new Vector3(0.024f, 0.012f, 0.012f), DarkHair, PrimitiveType.Sphere);
            }
            Merge(head);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.76f; col.radius = 0.28f; col.center = Vector3.up * 0.88f;
            return achar;
        }

        public static WeddingGuest KhmerGuestFemale(Transform root, string name, string role, Material blouseMat, Material skirtMat, string greeting, string wedding, string help)
        {
            var guest = root.gameObject.AddComponent<WeddingGuest>();
            guest.displayName = name; guest.role = role;
            guest.greeting = greeting; guest.weddingAnswer = wedding; guest.helpAnswer = help;

            var torso = Group("Khmer Female Silk Attire", root, Vector3.zero);
            Part("Silk Blouse", torso, new Vector3(0f, 1.20f, 0f), new Vector3(0.36f, 0.28f, 0.23f), blouseMat);
            var shawl = Part("Silk Scarf", torso, new Vector3(-0.08f, 1.25f, 0.06f), new Vector3(0.12f, 0.30f, 0.06f), KhmerGoldSilk, PrimitiveType.Cube);
            shawl.localEulerAngles = new Vector3(0f, 10f, -20f);
            Part("Sampot Skirt", torso, new Vector3(0f, 0.72f, 0f), new Vector3(0.35f, 0.44f, 0.25f), skirtMat);
            Merge(torso);

            Limb("Left Leg", root, new Vector3(-0.09f, 0.80f, 0f), skirtMat, skirtMat, TraditionalSandal, true);
            Limb("Right Leg", root, new Vector3(0.09f, 0.80f, 0f), skirtMat, skirtMat, TraditionalSandal, true);
            guest.leftArm = Limb("Left Arm", root, new Vector3(-0.23f, 1.42f, 0f), blouseMat, SkinFair, TraditionalSandal, false);
            guest.rightArm = Limb("Right Arm", root, new Vector3(0.23f, 1.42f, 0f), blouseMat, SkinFair, TraditionalSandal, false);

            var head = Group("Head", root, new Vector3(0f, 1.54f, 0f));
            guest.head = head;
            Part("Neck", head, new Vector3(0f, -0.055f, 0f), new Vector3(0.10f, 0.09f, 0.10f), SkinFair);
            Part("Face", head, new Vector3(0f, 0.11f, 0.015f), new Vector3(0.21f, 0.27f, 0.22f), SkinFair, PrimitiveType.Sphere);
            Part("Hair Bun", head, new Vector3(0f, 0.21f, -0.02f), new Vector3(0.22f, 0.16f, 0.22f), DarkHair, PrimitiveType.Sphere);
            Part("Nose", head, new Vector3(0f, 0.10f, 0.125f), new Vector3(0.035f, 0.055f, 0.038f), SkinFair, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Earring", head, new Vector3(side * 0.11f, 0.08f, 0f), Vector3.one * 0.018f, GoldJewelry, PrimitiveType.Sphere);
                Part("Eye", head, new Vector3(side * 0.042f, 0.135f, 0.112f), new Vector3(0.024f, 0.011f, 0.012f), DarkHair, PrimitiveType.Sphere);
            }
            Merge(head);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.70f; col.radius = 0.27f; col.center = Vector3.up * 0.85f;
            return guest;
        }

        public static WeddingGuest KhmerGuestMale(Transform root, string name, string role, Material shirtMat, bool hasKrama, string greeting, string wedding, string help)
        {
            var guest = root.gameObject.AddComponent<WeddingGuest>();
            guest.displayName = name; guest.role = role;
            guest.greeting = greeting; guest.weddingAnswer = wedding; guest.helpAnswer = help;

            var torso = Group("Formal Shirt and Trousers", root, Vector3.zero);
            Part("Formal Shirt", torso, new Vector3(0f, 1.23f, 0f), new Vector3(0.40f, 0.29f, 0.25f), shirtMat);
            Part("Waist", torso, new Vector3(0f, 0.91f, 0f), new Vector3(0.33f, 0.15f, 0.22f), CharcoalTrousers);
            if (hasKrama)
            {
                var krama = Part("Krama Scarf", torso, new Vector3(-0.06f, 1.25f, 0.08f), new Vector3(0.14f, 0.32f, 0.07f), CambodianKramaRed, PrimitiveType.Cube);
                krama.localEulerAngles = new Vector3(0f, 10f, -22f);
            }
            Merge(torso);

            Limb("Left Leg", root, new Vector3(-0.105f, 0.88f, 0f), CharcoalTrousers, CharcoalTrousers, FormalBlackShoe, true);
            Limb("Right Leg", root, new Vector3(0.105f, 0.88f, 0f), CharcoalTrousers, CharcoalTrousers, FormalBlackShoe, true);
            guest.leftArm = Limb("Left Arm", root, new Vector3(-0.25f, 1.47f, 0f), shirtMat, SkinTan, FormalBlackShoe, false);
            guest.rightArm = Limb("Right Arm", root, new Vector3(0.25f, 1.47f, 0f), shirtMat, SkinTan, FormalBlackShoe, false);

            var head = Group("Head", root, new Vector3(0f, 1.58f, 0f));
            guest.head = head;
            Part("Neck", head, new Vector3(0f, -0.055f, 0f), new Vector3(0.11f, 0.10f, 0.11f), SkinTan);
            Part("Face", head, new Vector3(0f, 0.12f, 0.015f), new Vector3(0.23f, 0.30f, 0.24f), SkinTan, PrimitiveType.Sphere);
            Part("Hair", head, new Vector3(0f, 0.215f, -0.01f), new Vector3(0.236f, 0.15f, 0.235f), DarkHair, PrimitiveType.Sphere);
            Part("Nose", head, new Vector3(0f, 0.11f, 0.135f), new Vector3(0.04f, 0.065f, 0.045f), SkinTan, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
                Part("Eye", head, new Vector3(side * 0.047f, 0.148f, 0.122f), new Vector3(0.027f, 0.012f, 0.012f), DarkHair, PrimitiveType.Sphere);
            Merge(head);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.78f; col.radius = 0.29f; col.center = Vector3.up * 0.89f;
            return guest;
        }

        public static WeddingGuest KhmerCook(Transform root, string name)
        {
            var cook = root.gameObject.AddComponent<WeddingGuest>();
            cook.displayName = name;
            cook.role = "Village Banquet Cook";
            cook.greeting = "The beef Lok Lak and Samlor Kari are simmering! We've prepared enough for the whole village.";
            cook.weddingAnswer = "Feeding a hundred guests takes six wood stoves and three hours of continuous stirring.";
            cook.helpAnswer = "Careful around the boiling soup pots behind the stilt house.";

            var torso = Group("Cook Attire", root, Vector3.zero);
            Part("Light Cotton Shirt", torso, new Vector3(0f, 1.22f, 0f), new Vector3(0.40f, 0.28f, 0.26f), KhmerIvorySilk);
            Part("Rolled Trousers", torso, new Vector3(0f, 0.90f, 0f), new Vector3(0.33f, 0.15f, 0.23f), CharcoalTrousers);
            Part("Krama Apron", torso, new Vector3(0f, 0.85f, 0.08f), new Vector3(0.36f, 0.24f, 0.08f), CambodianKramaBlue, PrimitiveType.Cube);
            Merge(torso);

            Limb("Left Leg", root, new Vector3(-0.10f, 0.85f, 0f), CharcoalTrousers, SkinTan, TraditionalSandal, true);
            Limb("Right Leg", root, new Vector3(0.10f, 0.85f, 0f), CharcoalTrousers, SkinTan, TraditionalSandal, true);
            cook.leftArm = Limb("Left Arm", root, new Vector3(-0.25f, 1.45f, 0f), KhmerIvorySilk, SkinTan, TraditionalSandal, false);
            cook.rightArm = Limb("Right Arm", root, new Vector3(0.25f, 1.45f, 0f), KhmerIvorySilk, SkinTan, TraditionalSandal, false);

            var head = Group("Head", root, new Vector3(0f, 1.56f, 0f));
            cook.head = head;
            Part("Neck", head, new Vector3(0f, -0.055f, 0f), new Vector3(0.11f, 0.10f, 0.11f), SkinTan);
            Part("Face", head, new Vector3(0f, 0.12f, 0.015f), new Vector3(0.23f, 0.29f, 0.23f), SkinTan, PrimitiveType.Sphere);
            Part("Headband Krama", head, new Vector3(0f, 0.18f, 0.02f), new Vector3(0.245f, 0.055f, 0.245f), CambodianKramaBlue, PrimitiveType.Cylinder);
            Part("Hair", head, new Vector3(0f, 0.22f, -0.01f), new Vector3(0.235f, 0.14f, 0.235f), DarkHair, PrimitiveType.Sphere);
            Merge(head);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.76f; col.radius = 0.29f; col.center = Vector3.up * 0.88f;
            return cook;
        }

        public static WeddingGuest Guest(Transform root, string name, Color shirtColor)
        {
            var mat = Mat(name + " Shirt", shirtColor);
            return KhmerGuestMale(root, name, "Wedding Guest", mat, false,
                "Congratulations on your wedding day!",
                "The wedding marquee looks wonderful.",
                "Feel free to look around and greet the relatives.");
        }
    }
}
