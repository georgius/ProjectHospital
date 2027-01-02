namespace ModAdvancedGameChanges.Constants
{
    public static class Tags
    {
        public static class Mod
        {
            public const string DoctorTrainingWorkspace = "doctor_training_workspace";
            public const string NurseTrainingWorkspace = "nurse_training_workspace";
            public const string LabSpecialistTrainingWorkspace = "lab_specialist_training_workspace";
            public const string JanitorTrainingWorkspace = "janitor_training_workspace";
            public const string ExamWorkspace = "exam_workspace";
            public const string TraineeWorkspace = "trainee_workspace";
            public const string ConsultantWorkspace = "consultant_workspace";
        }

        public static class Vanilla
        {
            public const string AnestheticMachine = "anesthetic_machine";
            public const string AnyOutpatientOffice = "any_outpatient_office";
            public const string Audiometer = "audiometer";
            public const string AudiometerUI = "ui_audiometer";
            public const string BiohazardTrash = "biohazard_trash";
            public const string CleanHands = "clean_hands";
            public const string FumeHood = "fume_hood";
            public const string Microscope = "microscope";
            public const string Incubator = "mic_incubator";
            public const string HematologyAnalyzer = "hematoanalyzer";
            public const string LabAnalyzer = "lab_analyzer";
            public const string StoolAnalyzer = "stool_analyzer";
            public const string Ultracentrifuge = "ultracentrifuge";
            /// <summary>
            /// RIA analyzer in lab test steps, used also in lower case <see cref="RiaLowerCase"/>.
            /// </summary>
            public const string Ria = "RIA";
            public const string RiaLowerCase = "ria";
            /// <summary>
            /// Thermal cycler in lab test steps.
            /// </summary>
            public const string ThermalCycler = "pcr";
            public const string MedicalFridge = "medical_fridge";
            public const string BeamerScreen = "ui_beamer_screen";
            public const string Bookcase = "ui_bookcase";
            /// <summary>
            /// Small bookcase on a wall, it has also <see cref="Bookcase"/>.
            /// </summary>
            public const string Bookshelf = "bookshelf";
            public const string Cafeteria = "cafeteria";
            public const string CafeteriaBoard = "ui_cafeteria_board";
            public const string ChairOffice = "ui_chair_office";
            public const string Classroom = "classroom";
            public const string CoffeeMachine = "coffee_machine";
            public const string CommonRoom = "common_room";
            public const string Computer = "pc";
            public const string Corridor = "corridor";
            public const string Decoration = "decoration";
            public const string DonutSnack = "ui_donut_snack";
            public const string Defibrillator = "defibrillator";
            public const string Distraction = "distraction";
            public const string Dressing = "dressing";
            public const string DrugShelfPharmacist = "ui_drug_shelf";
            public const string DrugShelfCustomer = "ui_drug_shelf_optional";
            public const string Dryer = "dryer";
            public const string Eating = "eating";
            public const string Elevator = "elevator";
            public const string Education = "education";
            /// <summary>
            /// All equipment cabinets, also the mobile one.
            /// </summary>
            public const string EquipmentCabinet = "doc_equipment";
            public const string FruitSnack = "ui_fruit_snack";
            public const string InternalMedicineOffice = "internal_medicine_office";
            /// <summary>
            /// Object, on which a patient can lie. Together with <see cref="Rest"/> only sofas (not fancy chair).
            /// </summary>
            public const string Hospitalization = "hospitalization";
            public const string HospitalizedPatient = "hospitalized_patient";
            public const string StretcherPatient = "stretcher_patient";
            public const string StretcherPatientX = "stretcher_patient_x";
            public const string TransportPoint = "transport_point";
            public const string WheelchairPatient = "wheelchair_patient";
            public const string Inventory = "inventory";
            public const string Juice = "ui_juice";
            public const string LabSpecialistWorkspace = "lab_specialist_workspace";
            public const string StatLab = "stat_lab";
            public const string StatLabExam = "stat_lab_exam";
            /// <summary>
            /// Lab equipment in lab test steps, the same as <see cref="StatLabExam"/>.
            /// </summary>
            public const string LabEquipment = "lab_eq";
            public const string LunchRoom = "lunch_room";
            public const string MealCounter = "ui_meal_counter";
            /// <summary>
            /// Meal tray in nurse station, the source of food for hospitalized patients.
            /// </summary>
            public const string MealTray = "lunch_cart";
            /// <summary>
            /// Computer on wheels, used standing, without a chair.
            /// </summary>
            public const string MobileWorkstation = "mobile_workstation";
            public const string NurseReception = "nurse_reception";
            public const string OperatingRoom = "operating_room";
            public const string OperatingTable = "operating_table";
            public const string Printer = "printer";
            /// <summary>
            /// All printers (<see cref="Printer"/> is only the small one).
            /// </summary>
            public const string PrinterUse = "printer_use";
            /// <summary>
            /// Rooms, in which hospitalized patients get food: observation room, ward, HDU.
            /// </summary>
            public const string PatientLunch = "patient_lunch";
            public const string PatientMedicine = "patient_medicine";
            public const string PathologyViewer = "ui_pathology_viewer";
            public const string Queue = "queue";
            public const string QueueMonitor = "queue_next";
            public const string RadiologyViewer = "radiology_viewer";
            public const string Refreshments = "ui_refreshments";
            public const string Rest = "rest";
            public const string ScrubsShelf = "scrubs_shelf";
            public const string Sitting = "sitting";
            /// <summary>
            /// Snacks in cafeteria: sandwich, fruit, donut.
            /// </summary>
            public const string Snacks = "ui_snacks";
            /// <summary>
            /// Objects from which employees take food for staff lunch: fridge, meal counter.
            /// </summary>
            public const string StaffLunch = "staff_lunch";
            public const string Television = "tv_common";
            public const string Vending = "vending";
            public const string WaitingRoom = "waiting_room";
            public const string WarmingCabinet = "warming_cabinet";
            public const string Washing = "washing";
            public const string Whiteboard = "whiteboard";
            public const string WhiteboardUI = "ui_whiteboard";
            public const string XrayViewer = "xray_viewer";

            public const string JanitorAdminWorkplace = "janitor_admin_workplace";
            public const string JanitorWorkspace = "janitor_workspace";

            public const string HospitalizationWorkspace = "hospitalization_workspace";
            public const string SonographyUnit = "sonography_unit";
            public const string CardioUnit = "cardio_unit";
            public const string NeurologyUnit = "neurology_unit";
            public const string Pharmacy = "pharmacy";
            public const string GiftShop = "gift_shop";
            public const string JanitorAdmin = "janitor_admin";
        }
    }
}
