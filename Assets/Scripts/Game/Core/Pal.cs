using UnityEngine;

namespace Phenomenon
{
    /// <summary>Палитра в духе советского плаката и полевой геологии.</summary>
    public static class Pal
    {
        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        public static readonly Color Red = Hex("B0281F");
        public static readonly Color DarkRed = Hex("6E1410");
        public static readonly Color Cream = Hex("EDE3C8");
        public static readonly Color Paper = Hex("E2D6B4");
        public static readonly Color PaperDark = Hex("C9BA92");
        public static readonly Color Ink = Hex("1C1A17");
        public static readonly Color InkSoft = Hex("2A2622");
        public static readonly Color Ochre = Hex("D29A2E");
        public static readonly Color Gold = Hex("E6B84A");
        public static readonly Color Steppe = Hex("C4A066");
        public static readonly Color SteppeDark = Hex("9A7442");
        public static readonly Color Grass = Hex("8C8A4A");
        public static readonly Color SpringGrass = Hex("7A9A45");
        public static readonly Color Khaki = Hex("7D7448");
        public static readonly Color Olive = Hex("56623A");
        public static readonly Color Coat = Hex("2F2B29");
        public static readonly Color Leather = Hex("4A3022");
        public static readonly Color Skin = Hex("C89670");
        public static readonly Color SkinDark = Hex("A97A55");
        public static readonly Color Hair = Hex("17120F");
        public static readonly Color GreyHair = Hex("8D8A86");
        public static readonly Color Steel = Hex("59656C");
        public static readonly Color Wood = Hex("7A5233");
        public static readonly Color WoodDark = Hex("4E3322");
        public static readonly Color Canvas = Hex("D6CAA8");
        public static readonly Color Felt = Hex("E4D9BF");
        public static readonly Color Malachite = Hex("2E9E7E");
        public static readonly Color Azurite = Hex("2D5E9E");
        public static readonly Color Copper = Hex("B8653A");
        public static readonly Color Bornite = Hex("6A4A5E");
        public static readonly Color Chalco = Hex("C9A13A");
        public static readonly Color LampGreen = Hex("1D6A45");
        public static readonly Color Snow = Hex("E6ECF0");
        public static readonly Color Stone = Hex("8E8A82");
        public static readonly Color StoneDark = Hex("5E5A54");
        public static readonly Color Brick = Hex("9A4A36");
        public static readonly Color Plaster = Hex("D9CBB0");
        public static readonly Color PlasterYellow = Hex("D8B66A");
        public static readonly Color WallGreen = Hex("4F6B58");
        public static readonly Color Navy = Hex("2C3A4E");
        public static readonly Color Manganese = Hex("2E2A33");
        public static readonly Color Poplar = Hex("5F8236");
        public static readonly Color Leaf = Hex("6E9A40");
        public static readonly Color Blossom = Hex("F2D6DC");
        public static readonly Color Water = Hex("5E8FA0");
        public static readonly Color Mountain = Hex("6E7486");
        public static readonly Color Glass = Hex("23303A");
        public static readonly Color LightWarm = Hex("FFD9A0");
    }
}
