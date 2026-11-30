namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What a module is. A hull socket lists the types it accepts; a module keeps one of these.
    /// </summary>
    public enum SpaceSlotType
    {
        /// <summary>
        /// Оружие, пушки. Игрок может отдать каждой пушке свой приказ и свою цель.
        /// </summary>
        Weapon,

        /// <summary>
        /// Двигатели. Задают скорость и инерцию корабля.
        /// </summary>
        Engine,

        /// <summary>
        /// Щиты. У корпуса нет своей прочности щита: все очки щита дают только установленные модули этого типа.
        /// </summary>
        Shield,

        /// <summary>
        /// Добывающее оборудование. Получает полезные ископаемые из газовых облаков, астероидов и других источников.
        /// </summary>
        Mining,

        /// <summary>
        /// Пусковая установка. Отдельный вид вооружения: ракеты, со своим приказом и своей целью.
        /// </summary>
        Launcher,

        /// <summary>
        /// Дроны. Гнездо для дронов.
        /// </summary>
        Drone
    }
}
