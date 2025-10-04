using System;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.Helpers
{
    public static class EnumItems
    {
        public static Array FanStates => Enum.GetValues(typeof(Fan.FanState));
        public static Array FanTypes => Enum.GetValues(typeof(FanType));
    }
}
