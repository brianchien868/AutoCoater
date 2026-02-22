using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using System.Xml;
using System.IO;

namespace AutoCoater
{
    public partial class XMLForm : Form
    {
        private Locale Lang = Locale.en_US;
        private Dictionary<string, string> StringMap;
        private Dictionary<string, List<string>> StringArrayMap;

        public XMLForm()
        {
            InitializeComponent();

            StringMap = new Dictionary<string, string>();
            StringArrayMap = new Dictionary<string, List<string>>();
            ReadXML();
            Print();
        }

        private void ReadXML()
        {
            string file;
            if (Lang == Locale.en_US)
            {
                file = "resources/values/en_US/strings.xml";
            }
            else if (Lang == Locale.zh_CN)
            {
                file = "resources/values/zh_CN/strings.xml";
            }
            else if (Lang == Locale.zh_TW)
            {
                file = "resources/values/zh_TW/strings.xml";
            }
            else
            {
                file = "resources/values/en_US/strings.xml";
            }

            FileStream fs = new FileStream(file, FileMode.Open);
            StreamReader sr = new StreamReader(fs, Encoding.UTF8);
            XmlReader reader = XmlReader.Create(sr);
            while (reader.Read())
            {
                if (reader.Name == "string")
                {
                    ReadString(reader);
                }
                else if (reader.Name == "string-array")
                {
                    ReadStringArray(reader);
                }
            }
            sr.Close();
            fs.Close();
        }

        private void ReadString(XmlReader reader)
        {
            string key = string.Empty;
            if (reader.MoveToAttribute("name"))
            {
                key = reader.Value;
                reader.MoveToElement();
                if (key != string.Empty)
                {
                    reader.Read();
                    StringMap.Add(key, reader.Value);
                }
            }
        }

        private void ReadStringArray(XmlReader reader)
        {
            string key = string.Empty;
            List<string> values = new List<string>();
            if (reader.MoveToAttribute("name"))
            {
                key = reader.Value;
            }
            reader.MoveToElement();

            if (key == string.Empty)
            {
                return;
            }
            while (reader.Read())
            {
                if (reader.IsStartElement() && reader.Name == "item")
                {
                    reader.Read();
                    values.Add(reader.Value);
                }
                else if (reader.Name == "string-array")
                {
                    break;
                }
            }
            StringArrayMap.Add(key, values);
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            if (Lang == Locale.en_US)
            {
                Lang = Locale.zh_CN;
                StringMap.Clear();
                StringArrayMap.Clear();
                ReadXML();
                Print();
            }
            else if (Lang == Locale.zh_CN)
            {
                Lang = Locale.zh_TW;
                StringMap.Clear();
                StringArrayMap.Clear();
                ReadXML();
                Print();
            }
            else if (Lang == Locale.zh_TW)
            {
                Lang = Locale.en_US;
                StringMap.Clear();
                StringArrayMap.Clear();
                ReadXML();
                Print();
            }
        }

        private void Print()
        {
            lblContent.Text = string.Empty;
            StringBuilder content = new StringBuilder();
            foreach (KeyValuePair<string, string> pair in StringMap)
            {
                content.AppendLine(pair.Key + "=" + pair.Value);
            }
            foreach (KeyValuePair<string, List<string>> pair in StringArrayMap)
            {
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    content.AppendLine(pair.Key + "=" + pair.Value[i]);
                }
            }
            lblContent.Text = content.ToString();
        }
    }
}
