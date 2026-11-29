public static class TutorialContent
{
    public struct Hint
    {
        public string name, title, text;
        public int xMin, yMin, xMax, yMax;

        public Hint(string name, int xMin, int yMin, int xMax, int yMax, string title, string text)
        {
            this.name = name; this.xMin = xMin; this.yMin = yMin; this.xMax = xMax; this.yMax = yMax;
            this.title = title; this.text = text;
        }
    }

    public static readonly Hint[] Hints =
    {
        new Hint("Hint_A1", 0, 0, 11, 11, "MOVERSE Y GRAVEDAD",
            "<b>← →</b> para andar. No puedes saltar: pulsa <b>W</b> y la gravedad se invierte, " +
            "caminarás por el techo. Pasa el muro por arriba... ¡sin caer en los pinchos!"),
        new Hint("Hint_A2", 14, 0, 23, 11, "VOLVER AL SUELO",
            "Pulsa <b>S</b> para volver a caer. Solo tienes <b>3 cambios de gravedad</b> hasta pisar " +
            "suelo de roca. Este muro se pasa por debajo."),
        new Hint("Hint_A3", 24, 0, 33, 11, "AGUJERO NEGRO",
            "En el suelo, <b>mantén la tecla de tu gravedad</b> (aquí S) 3 s: te aplastarás y te tragará un " +
            "agujero negro. Haz <b>click</b> dentro del círculo para abrir un agujero blanco y salir disparado."),
        new Hint("Hint_B", 34, 0, 63, 29, "PAREDES",
            "<b>A / D</b>: gravedad lateral. Las paredes pasan a ser suelo y <b>↑ ↓</b> te mueven por ellas. " +
            "Las plataformas holográficas se pisan, pero no recargan los cambios. La salida está arriba a la derecha."),
        new Hint("Hint_C", 64, 24, 79, 27, "INERCIA",
            "Más de <b>5 s en el aire</b> = inercia alta (la cámara vibra): rompes cristales y recuperas los 3 cambios, " +
            "pero chocar contra la roca te rompe a ti. Pulsa <b>S</b> y déjate caer sin tocar nada."),
        new Hint("Hint_D", 60, -90, 99, -76, "SALVARTE",
            "Ahora en horizontal: pulsa <b>D</b> y cae por el túnel hasta el cristal. Si vas a chocar, cambia la gravedad " +
            "<b>justo antes</b>: deslizarás y quedarás aturdido en vez de romperte (con más de 8 s, ni eso)."),
        new Hint("Hint_E", 191, -90, 215, -80, "EL GIRO",
            "Ponte bajo el hueco y pulsa <b>W</b>. Arriba, pulsa <b>A</b> justo al pasar el túnel: la velocidad se conserva " +
            "al girar. Si te paras antes no tendrás inercia: vuelve con D y S."),
    };
}
