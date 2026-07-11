using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace coal_Calorific
{
    public class CalibrationResult
    {
        public string SampleId { get; set; }
        public double SampleWeight { get; set; }
        public double HeatCapacity { get; set; }
        public double StandardCalorific { get; set; }
        public double TemperatureRise { get; set; } // ΔT
        public DateTime TestTime { get; set; }
        public bool IsSelected { get; set; } // For UI selection
    }

    public class CalibrationHistory
    {
        private static string FilePath = "calibration_history.xml";
        private static List<CalibrationResult> _results;

        public static List<CalibrationResult> Results
        {
            get
            {
                if (_results == null)
                {
                    Load();
                }
                return _results;
            }
        }

        public static void Add(CalibrationResult result)
        {
            Results.Add(result);
            Save();
        }

        public static void Remove(CalibrationResult result)
        {
            Results.Remove(result);
            Save();
        }

        public static void Save()
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(List<CalibrationResult>));
                using (TextWriter writer = new StreamWriter(FilePath))
                {
                    serializer.Serialize(writer, _results);
                }
            }
            catch (Exception)
            {
                // Handle error
            }
        }

        public static void Load()
        {
            if (!File.Exists(FilePath))
            {
                _results = new List<CalibrationResult>();
                return;
            }

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(List<CalibrationResult>));
                using (TextReader reader = new StreamReader(FilePath))
                {
                    _results = (List<CalibrationResult>)serializer.Deserialize(reader);
                }
            }
            catch
            {
                _results = new List<CalibrationResult>();
            }
        }
    }
}
