// AeroMod.UI/Services/SerializationService.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AeroMod.Domain.Entities;
using AeroMod.UI.DTO;

namespace AeroMod.UI.Services
{
    /// <summary>
    /// Сервис сохранения/загрузки проекта .aeromod (JSON).
    /// Устойчив к старым файлам: нормализует null-коллекции, пустые даты и т.п.
    /// </summary>
    public sealed class SerializationService
    {
        private const string CurrentSchemaVersion = "1.1";
        private static readonly Version FlowUnitsMigrationVersion = new(1, 1);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            AllowTrailingCommas = true,
            // Разрешаем читать числа, записанные строками (устаревшие/ручные правки)
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            WriteIndented = true
        };

        /// <summary>Сохранить проект в JSON.</summary>
        public async Task SaveAsync(string path, ProjectDto dto)
        {
            if (dto is null) throw new ArgumentNullException(nameof(dto));
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу пуст.", nameof(path));

            dto.SchemaVersion = CurrentSchemaVersion;
            dto.AppVersion ??= GetAppVersion();
            dto.SavedUtc = DateTime.UtcNow;

            Normalize(dto); // чтобы ничего не отвалилось при сериализации
            Validate(dto);

            var json = JsonSerializer.Serialize(dto, JsonOptions);

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            if (File.Exists(path))
            {
                try { File.Copy(path, path + ".bak", overwrite: true); } catch { /* не критично */ }
            }

            await File.WriteAllTextAsync(path, json, Encoding.UTF8).ConfigureAwait(false);
        }

        /// <summary>Загрузить проект из JSON.</summary>
        public async Task<ProjectDto> LoadAsync(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу пуст.", nameof(path));
            if (!File.Exists(path))
                throw new FileNotFoundException("Файл не найден.", path);

            var json = await File.ReadAllTextAsync(path, Encoding.UTF8).ConfigureAwait(false);

            ProjectDto dto;
            try
            {
                dto = JsonSerializer.Deserialize<ProjectDto>(json, JsonOptions)
                      ?? throw new InvalidDataException("Некорректный формат .aeromod");
            }
            catch (JsonException jx)
            {
                // Более понятная ошибка с контекстом
                throw new InvalidDataException($"Ошибка чтения .aeromod: {jx.Message}", jx);
            }

            Normalize(dto); // чинит null-коллекции и пустые даты
            ApplyMigrations(dto);
            Validate(dto);
            return dto;
        }

        // ================== Вспомогательные ==================

        private static string GetAppVersion()
        {
            try
            {
                var asm = typeof(SerializationService).Assembly.GetName();
                return $"{asm.Name} {asm.Version}";
            }
            catch { return "AeroMod.UI"; }
        }

        /// <summary>
        /// Нормализация после загрузки/перед сохранением:
        /// - заменяет null-коллекции на пустые
        /// - чинит пустые даты (например, Branch.LastUpdated = default)
        /// - гарантирует наличие View
        /// </summary>
        private static void Normalize(ProjectDto dto)
        {
            dto.Mines ??= new();
            dto.Plasts ??= new();
            dto.Branches ??= new();
            dto.Nodes ??= new();
            dto.Fans ??= new();
            dto.Dampers ??= new();
            dto.Equipments ??= new();
            dto.Sensors ??= new();
            dto.Persons ??= new();
            dto.Crosscuts ??= new();
            dto.View ??= new();

            // Починка пустых дат у ветвей (причина прежних падений на null/empty)
            foreach (var b in dto.Branches)
            {
                // Если тип у LastUpdated — DateTime (не Nullable) и он равен default, задаём текущее UTC.
                // Если LastUpdated у вас Nullable<DateTime> — этот блок безвреден.
                if (b.LastUpdated == default)
                    b.LastUpdated = dto.SavedUtc == default ? DateTime.UtcNow : dto.SavedUtc;
            }

            // Убираем NaN/Infinity из чисел — System.Text.Json не любит такие значения
            foreach (var b in dto.Branches)
            {
                b.QCalc = FixFinite(b.QCalc);
                b.QFact = FixFinite(b.QFact);
                b.AirVelocity = FixFinite(b.AirVelocity);
                b.Depression = FixFinite(b.Depression);
                b.ResistanceCalc = FixFinite(b.ResistanceCalc);
                b.ResistanceFact = FixFinite(b.ResistanceFact);
                b.CrossSectionArea = FixFinite(b.CrossSectionArea);
                b.Perimeter = FixFinite(b.Perimeter);
                b.Length = FixFinite(b.Length);
                b.GasEmission = FixFinite(b.GasEmission);
                b.Degasification = FixFinite(b.Degasification);
                b.WaterFlow = FixFinite(b.WaterFlow);
                b.MethanePercent = FixFinite(b.MethanePercent);
                b.CO2Percent = FixFinite(b.CO2Percent);
                b.OxygenPercent = FixFinite(b.OxygenPercent);
                b.Roughness = FixFinite(b.Roughness);
                b.LeakageCoeff = FixFinite(b.LeakageCoeff);
                b.DustIndex = FixFinite(b.DustIndex);
                b.AirTemperature = FixFinite(b.AirTemperature);
                b.Humidity = FixFinite(b.Humidity);
                b.SlopeAngle = FixFinite(b.SlopeAngle);
            }

            foreach (var f in dto.Fans)
            {
                f.Power = FixFinite(f.Power);
                f.Capacity = FixFinite(f.Capacity);
                f.Pressure = FixFinite(f.Pressure);
                f.Efficiency = FixFinite(f.Efficiency);
                f.SwitchTime = FixFinite(f.SwitchTime);
                f.BladeAngle = FixFinite(f.BladeAngle);
                // BranchId может быть null — это допустимо
            }

            foreach (var d in dto.Dampers)
            {
                d.Position = FixFinite(d.Position);
                d.Kv = FixFinite(d.Kv);
                d.ActuationTime = FixFinite(d.ActuationTime);
            }

            foreach (var s in dto.Sensors)
            {
                s.Value = FixFinite(s.Value);
                s.Threshold = FixFinite(s.Threshold);
                s.AlarmThreshold = FixFinite(s.AlarmThreshold);
                s.AvgWindow = FixFinite(s.AvgWindow);
                s.Reliability = FixFinite(s.Reliability);
            }

            foreach (var n in dto.Nodes)
            {
                n.X = FixFinite(n.X);
                n.Y = FixFinite(n.Y);
                n.Z = FixFinite(n.Z);
            }
        }

        private static double FixFinite(double v) =>
            double.IsFinite(v) ? v : 0.0;

        /// <summary>
        /// Валидация целостности ссылок и уникальности идентификаторов.
        /// Бросает InvalidDataException с понятным сообщением.
        /// </summary>
        private static void Validate(ProjectDto dto)
        {
            void CheckUnique<T>(IEnumerable<T> items, Func<T, int> selector, string name)
            {
                var dups = items.GroupBy(selector).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                if (dups.Count > 0)
                    throw new InvalidDataException($"{name}: дублирующиеся Id: {string.Join(", ", dups)}");
            }

            CheckUnique(dto.Mines, x => x.Id, nameof(dto.Mines));
            CheckUnique(dto.Plasts, x => x.Id, nameof(dto.Plasts));
            CheckUnique(dto.Branches, x => x.Id, nameof(dto.Branches));
            CheckUnique(dto.Nodes, x => x.Id, nameof(dto.Nodes));
            CheckUnique(dto.Fans, x => x.Id, nameof(dto.Fans));
            CheckUnique(dto.Dampers, x => x.Id, nameof(dto.Dampers));
            CheckUnique(dto.Equipments, x => x.Id, nameof(dto.Equipments));
            CheckUnique(dto.Sensors, x => x.Id, nameof(dto.Sensors));
            CheckUnique(dto.Persons, x => x.Id, nameof(dto.Persons));
            CheckUnique(dto.Crosscuts, x => x.Id, nameof(dto.Crosscuts));

            var mineIds = dto.Mines.Select(m => m.Id).ToHashSet();
            var plastIds = dto.Plasts.Select(p => p.Id).ToHashSet();
            var nodeIds = dto.Nodes.Select(n => n.Id).ToHashSet();
            var branchIds = dto.Branches.Select(b => b.Id).ToHashSet();

            // Ссылки Branch -> Plast/Nodes
            var wrongPlast = dto.Branches.Where(b => !plastIds.Contains(b.PlastId)).Select(b => b.Id).ToList();
            if (wrongPlast.Count > 0)
                throw new InvalidDataException($"Branch.PlastId ссылается на несуществующие пласты. Ветви: {string.Join(", ", wrongPlast)}");

            var wrongNodes = dto.Branches
                .Where(b => !nodeIds.Contains(b.StartNodeId) || !nodeIds.Contains(b.EndNodeId))
                .Select(b => b.Id).ToList();
            if (wrongNodes.Count > 0)
                throw new InvalidDataException($"Branch.NodeId ссылается на несуществующие узлы. Ветви: {string.Join(", ", wrongNodes)}");

            // Прочие ссылки на ветви
            var eqWrong = dto.Equipments.Where(e => !branchIds.Contains(e.BranchId)).Select(e => e.Id).ToList();
            if (eqWrong.Count > 0)
                throw new InvalidDataException($"Equipment.BranchId ссылается на отсутствующую ветвь. Оборудование: {string.Join(", ", eqWrong)}");

            var sWrong = dto.Sensors.Where(s => !branchIds.Contains(s.BranchId)).Select(s => s.Id).ToList();
            if (sWrong.Count > 0)
                throw new InvalidDataException($"Sensor.BranchId ссылается на отсутствующую ветвь. Датчики: {string.Join(", ", sWrong)}");

            var pWrong = dto.Persons.Where(p => !branchIds.Contains(p.BranchId)).Select(p => p.Id).ToList();
            if (pWrong.Count > 0)
                throw new InvalidDataException($"Person.BranchId ссылается на отсутствующую ветвь. Люди: {string.Join(", ", pWrong)}");

            var dWrong = dto.Dampers.Where(d => !branchIds.Contains(d.BranchId)).Select(d => d.Id).ToList();
            if (dWrong.Count > 0)
                throw new InvalidDataException($"Damper.BranchId ссылается на отсутствующую ветвь. Перемычки: {string.Join(", ", dWrong)}");

            var cWrong = dto.Crosscuts.Where(c => !branchIds.Contains(c.BranchId)).Select(c => c.Id).ToList();
            if (cWrong.Count > 0)
                throw new InvalidDataException($"Crosscut.BranchId ссылается на отсутствующую ветвь. Квершлаги: {string.Join(", ", cWrong)}");

            // Вентиляторы: BranchId опционален, но если указан — должен существовать
            var fWrong = dto.Fans.Where(f => f.BranchId.HasValue && !branchIds.Contains(f.BranchId.Value))
                                 .Select(f => f.Id).ToList();
            if (fWrong.Count > 0)
                throw new InvalidDataException($"Fan.BranchId ссылается на отсутствующую ветвь. Вентиляторы: {string.Join(", ", fWrong)}");

            // Доп. быстрые проверки корректности геометрии (без фатального исключения — предупреждения можно добавить в UI)
            // Здесь оставим место под расширение при необходимости.
        }

        private static void ApplyMigrations(ProjectDto dto)
        {
            var schemaVersion = TryParseVersion(dto.SchemaVersion);
            if (schemaVersion == null || schemaVersion < FlowUnitsMigrationVersion)
            {
                ConvertFlowUnitsToSeconds(dto);
                dto.SchemaVersion = CurrentSchemaVersion;
            }
        }

        private static Version? TryParseVersion(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            return Version.TryParse(value, out var version) ? version : null;
        }

        private static void ConvertFlowUnitsToSeconds(ProjectDto dto)
        {
            const double minuteToSecond = 1.0 / 60.0;

            foreach (var branch in dto.Branches)
            {
                branch.QFact *= minuteToSecond;
                branch.QCalc *= minuteToSecond;
                branch.LeakFlowCalc *= minuteToSecond;
                branch.GasEmission *= minuteToSecond;
            }

            foreach (var fan in dto.Fans)
            {
                fan.Capacity *= minuteToSecond;
                if (fan.CurvePoints == null) continue;
                foreach (var point in fan.CurvePoints)
                    point.Flow *= minuteToSecond;
            }

        }
    }
}
