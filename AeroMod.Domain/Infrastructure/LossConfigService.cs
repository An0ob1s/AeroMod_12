using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Infrastructure
{
    /// <summary>
    /// Загрузка коэффициентов локальных потерь ζ и Cd из appsettings.json.
    /// </summary>
    public class LossConfigService : ILossConfigService
    {
        private readonly LossConfig _config;

        public LossConfigService(string? basePath = null, string fileName = "appsettings.json")
        {
            basePath ??= AppContext.BaseDirectory;
            var path = Path.Combine(basePath, fileName);
            _config = LoadConfig(path) ?? LossConfig.Default;
        }

        public double GetDamperZeta(Damper damper)
        {
            if (damper == null) return _config.Losses.Damper.DefaultZeta;
            var key = damper.Type.ToString();
            if (!_config.Losses.Damper.Types.TryGetValue(key, out var zeta))
                zeta = _config.Losses.Damper.DefaultZeta;

            var opening = Math.Clamp(damper.Opening, 0.05, 1.0);
            return zeta / (opening * opening);
        }

        public double GetRegulatorCd(Regulator regulator)
        {
            if (regulator == null) return _config.Losses.Regulator.DefaultCd;
            var key = string.IsNullOrWhiteSpace(regulator.Type) ? "Default" : regulator.Type;
            if (!_config.Losses.Regulator.Types.TryGetValue(key, out var cd))
                cd = _config.Losses.Regulator.DefaultCd;

            var opening = Math.Clamp(regulator.Opening, 0.05, 1.0);
            return cd * opening;
        }

        public double GetCrosscutZeta(Crosscut crosscut)
        {
            if (crosscut == null) return _config.Losses.Crosscut.DefaultZeta;
            return crosscut.IsClosed
                ? _config.Losses.Crosscut.ClosedZeta
                : _config.Losses.Crosscut.DefaultZeta;
        }

        public double GetObstructionZeta(Obstruction obstruction)
        {
            if (obstruction == null) return _config.Losses.Obstruction.DefaultZeta;
            var key = obstruction.Type.ToString();
            if (!_config.Losses.Obstruction.Types.TryGetValue(key, out var zeta))
                zeta = _config.Losses.Obstruction.DefaultZeta;
            return zeta;
        }

        public double GetLeakCd() => _config.Losses.Leak.Cd;

        private static LossConfig? LoadConfig(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var json = File.ReadAllText(path);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                return JsonSerializer.Deserialize<LossConfig>(json, options);
            }
            catch
            {
                return null;
            }
        }

        private class LossConfig
        {
            public LossSection Losses { get; set; } = new();

            public static LossConfig Default => new()
            {
                Losses = new LossSection()
            };
        }

        private class LossSection
        {
            public DamperSection Damper { get; set; } = new();
            public RegulatorSection Regulator { get; set; } = new();
            public CrosscutSection Crosscut { get; set; } = new();
            public ObstructionSection Obstruction { get; set; } = new();
            public LeakSection Leak { get; set; } = new();
        }

        private class DamperSection
        {
            public double DefaultZeta { get; set; } = 6.0;
            public Dictionary<string, double> Types { get; set; } = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Unknown"] = 6.0,
                ["Butterfly"] = 8.0,
                ["Slide"] = 10.0
            };
        }

        private class RegulatorSection
        {
            public double DefaultCd { get; set; } = 0.62;
            public Dictionary<string, double> Types { get; set; } = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Default"] = 0.62
            };
        }

        private class CrosscutSection
        {
            public double DefaultZeta { get; set; } = 15.0;
            public double ClosedZeta { get; set; } = 120.0;
        }

        private class ObstructionSection
        {
            public double DefaultZeta { get; set; } = 12.0;
            public Dictionary<string, double> Types { get; set; } = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Каменный"] = 14.0,
                ["Деревянный"] = 10.0,
                ["ОбрушениеКрепи"] = 18.0
            };
        }

        private class LeakSection
        {
            public double Cd { get; set; } = 0.68;
        }
    }
}
