// AeroMod.UI/DTO/ProjectDto.cs
using System;
using System.Collections.Generic;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.DTO
{
    /// <summary>
    /// Корневой DTO проекта (.aeromod): версии, данные домена и состояние UI.
    /// Списки хранят доменные сущности напрямую, чтобы не терять никакие поля.
    /// </summary>
    public class ProjectDto
    {
        // ---- Метаданные файла ----
        public string SchemaVersion { get; set; } = "1.0";
        public string AppVersion { get; set; } = "1.0.0";
        public DateTime SavedUtc { get; set; } = DateTime.UtcNow;
        public string Hash { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;

        // ---- Данные доменной модели (сохраняются полностью) ----
        public List<Mine> Mines { get; set; } = new();
        public List<Plast> Plasts { get; set; } = new();
        public List<Branch> Branches { get; set; } = new();
        public List<Node> Nodes { get; set; } = new();
        public List<Fan> Fans { get; set; } = new();
        public List<Damper> Dampers { get; set; } = new();
        public List<Equipment> Equipments { get; set; } = new();
        public List<Sensor> Sensors { get; set; } = new();
        public List<Person> Persons { get; set; } = new();
        public List<Crosscut> Crosscuts { get; set; } = new();

        // ---- Состояние интерфейса ----
        public ViewStateDto View { get; set; } = new();
    }

    /// <summary>
    /// Снимок состояния UI: выбранные вкладки, слои, фильтры, видимость таблиц и колонок.
    /// Имена свойств совпадают с биндингами в MainWindow.xaml.
    /// </summary>
    public class ViewStateDto
    {
        // Общие
        public int SelectedTabIndex { get; set; }
        public string ColorMode { get; set; } = "Default";  // значения из VisualizationColorMode
        public bool ShowLog { get; set; }

        // Слои на плане
        public bool LayerNodes { get; set; } = true;
        public bool LayerBranches { get; set; } = true;
        public bool LayerFans { get; set; } = true;
        public bool LayerDampers { get; set; } = true;
        public bool LayerEquipments { get; set; } = true;
        public bool LayerSensors { get; set; } = true;
        public bool LayerAnnotations { get; set; } = true;

        // Фильтры
        public bool FilterActiveBranches { get; set; }
        public bool FilterCritical { get; set; }

        // Какая таблица показана
        public bool ShowBranchesTable { get; set; } = true;
        public bool ShowNodesTable { get; set; } = true;
        public bool ShowFansTable { get; set; } = true;
        public bool ShowDampersTable { get; set; } = true;
        public bool ShowEquipmentsTable { get; set; } = true;
        public bool ShowPersonsTable { get; set; } = true;
        public bool ShowSensorsTable { get; set; } = true;

        // ---- Колонки (Выработки / Branch) ----
        public bool ShowColumnBranchId { get; set; } = true;
        public bool ShowColumnBranchPlastId { get; set; } = true;
        public bool ShowColumnBranchStartNodeId { get; set; } = true;
        public bool ShowColumnBranchEndNodeId { get; set; } = true;
        public bool ShowColumnBranchName { get; set; } = true;

        public bool ShowColumnBranchLength { get; set; } = true;
        public bool ShowColumnBranchCrossSection { get; set; } = true;
        public bool ShowColumnBranchPerimeter { get; set; } = true;
        public bool ShowColumnBranchSlopeAngle { get; set; } = true;

        public bool ShowColumnBranchSupportType { get; set; } = true;
        public bool ShowColumnBranchCategory { get; set; } = true;
        public bool ShowColumnBranchGeology { get; set; } = true;
        public bool ShowColumnBranchState { get; set; } = true;

        public bool ShowColumnBranchResistanceCalc { get; set; } = true;
        public bool ShowColumnBranchResistanceFact { get; set; } = true;
        public bool ShowColumnBranchAirVelocity { get; set; } = true;
        public bool ShowColumnBranchQFact { get; set; } = true;
        public bool ShowColumnBranchQCalc { get; set; } = true;
        public bool ShowColumnBranchDepression { get; set; } = true;
        public bool ShowColumnBranchIsReverseFlow { get; set; } = true;

        public bool ShowColumnBranchGasEmission { get; set; } = true;
        public bool ShowColumnBranchDegasification { get; set; } = true;
        public bool ShowColumnBranchWaterFlow { get; set; } = true;

        public bool ShowColumnBranchMethanePercent { get; set; } = true;
        public bool ShowColumnBranchCO2Percent { get; set; } = true;
        public bool ShowColumnBranchOxygenPercent { get; set; } = true;

        public bool ShowColumnBranchRoughness { get; set; } = true;
        public bool ShowColumnBranchLeakageCoeff { get; set; } = true;
        public bool ShowColumnBranchDustIndex { get; set; } = true;
        public bool ShowColumnBranchAirTemperature { get; set; } = true;
        public bool ShowColumnBranchHumidity { get; set; } = true;
        public bool ShowColumnBranchLastUpdated { get; set; } = true;

        // Дублирующая группа из меню "Управление колонками (выработки)"
        public bool ShowColumnLength { get; set; } = true;
        public bool ShowColumnCrossSection { get; set; } = true;
        public bool ShowColumnPerimeter { get; set; } = true;
        public bool ShowColumnResistance { get; set; } = true;
        public bool ShowColumnVelocity { get; set; } = true;
        public bool ShowColumnMethane { get; set; } = true;
        public bool ShowColumnCO2 { get; set; } = true;
        public bool ShowColumnOxygen { get; set; } = true;

        // ---- Колонки (Узлы / Node) ----
        public bool ShowColumnNodeId { get; set; } = true;
        public bool ShowColumnNodeX { get; set; } = true;
        public bool ShowColumnNodeY { get; set; } = true;
        public bool ShowColumnNodeZ { get; set; } = true;
        public bool ShowColumnNodeType { get; set; } = true;
        public bool ShowColumnNodePressure { get; set; } = false;
        public bool ShowColumnNodeVelocity { get; set; } = true;

        // ---- Колонки (Вентиляторы / Fan) ----
        public bool ShowColumnFanId { get; set; } = true;
        public bool ShowColumnFanName { get; set; } = true;
        public bool ShowColumnFanPower { get; set; } = true;
        public bool ShowColumnFanCapacity { get; set; } = true;
        public bool ShowColumnFanPressure { get; set; } = true;
        public bool ShowColumnFanEfficiency { get; set; } = true;
        public bool ShowColumnFanState { get; set; } = true;
        // если используешь привязку к штреку:
        public bool ShowColumnFanBranch { get; set; } = true;

        // ---- Колонки (Перемычки / Damper) ----
        public bool ShowColumnDamperId { get; set; } = true;
        public bool ShowColumnDamperType { get; set; } = true;
        public bool ShowColumnDamperState { get; set; } = true;
        public bool ShowColumnDamperOpening { get; set; } = true;

        // ---- Колонки (Люди / Person) ----
        public bool ShowColumnPersonId { get; set; } = true;
        public bool ShowColumnPersonName { get; set; } = true;
        public bool ShowColumnPersonSpeed { get; set; } = true;
        public bool ShowColumnPersonStrength { get; set; } = true;
        public bool ShowColumnPersonRole { get; set; } = true;

        // ---- Колонки (Датчики / Sensor) ----
        public bool ShowColumnSensorId { get; set; } = true;
        public bool ShowColumnSensorTag { get; set; } = true;
        public bool ShowColumnSensorType { get; set; } = true;
        public bool ShowColumnSensorValue { get; set; } = true;
        public bool ShowColumnSensorThreshold { get; set; } = true;
        public bool ShowColumnSensorUnits { get; set; } = true;
        public bool ShowColumnSensorStatus { get; set; } = true;
    }
}
