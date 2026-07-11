using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Windows.Forms;

namespace coal_Calorific
{
    // 1. 历史记录数据模型
    public class CoalTestRecord
    {
        public string SampleId { get; set; }
        public DateTime TestTime { get; set; }
        
        // Inputs
        public double SampleWeight { get; set; }
        public double Sulfur { get; set; }
        public double Hydrogen { get; set; }
        public double TotalMoisture { get; set; }
        public double AnalysisMoisture { get; set; }
        
        // Results (All in J/g for storage)
        public double Qb_ad { get; set; }
        public double Qgr_ad { get; set; }
        public double Qgr_d { get; set; }
        public double Qnet_v_ad { get; set; }
        public double Qnet_v_ar { get; set; }
    }

    // 2. 历史记录管理器
    public static class HistoryManager
    {
        private static string FilePath = "history_records.xml";
        private static List<CoalTestRecord> _records;

        public static List<CoalTestRecord> Records
        {
            get
            {
                if (_records == null) Load();
                return _records;
            }
        }

        public static void AddRecord(CoalTestRecord record)
        {
            if (_records == null) Load();
            _records.Add(record);
            Save();
        }

        public static void DeleteRecord(int index)
        {
            if (_records == null) Load();
            if (index >= 0 && index < _records.Count)
            {
                _records.RemoveAt(index);
                Save();
            }
        }

        public static void Save()
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(List<CoalTestRecord>));
                using (TextWriter writer = new StreamWriter(FilePath))
                {
                    serializer.Serialize(writer, _records);
                }
            }
            catch { }
        }

        private static void Load()
        {
            if (!File.Exists(FilePath))
            {
                _records = new List<CoalTestRecord>();
                return;
            }

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(List<CoalTestRecord>));
                using (TextReader reader = new StreamReader(FilePath))
                {
                    _records = (List<CoalTestRecord>)serializer.Deserialize(reader);
                }
            }
            catch
            {
                _records = new List<CoalTestRecord>();
            }
        }
    }
}
