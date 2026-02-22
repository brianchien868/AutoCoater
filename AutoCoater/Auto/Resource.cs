using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using System.Xml;

using CoaterLib;

namespace Auto
{
    public enum Locale
    {
        Default, en_US, zh_CN, zh_TW
    }

    //public struct Config
    //{
    //}

    public struct Text
    {
        public string info_choose_process_file;
        public string menu_file;
        public string menu_file_new;
        public string menu_file_open;
        public string menu_file_log;
        public string menu_file_port;
        public string menu_file_close;
        public string menu_file_exit;
        public string menu_deposit;
        public string menu_deposit_start;
        public string menu_deposit_restart;
        public string menu_deposit_skip;
        public string menu_deposit_stop;
        public string menu_edit;
        public string menu_edit_config;
        public string menu_edit_process;
        public string menu_edit_egun;
        public string menu_edit_ionsrc;
        public string menu_edit_material;
        public string menu_test;
        public string menu_test_xtal;
        public string menu_test_plc;
        public string menu_test_ionsrc;
        public string menu_language;
        public string menu_language_en_us;
        public string menu_language_zh_tw;
        public string title_alarm_dialog;
        public string title_check_pump_time;
        public string title_check_xtal_life;
        public string title_comport_setting;
        public string title_config_editor;
        public string title_deposit_restart;
        public string title_egun_editor;
        public string title_egun_power;
        public string title_finish_dialog;
        public string title_ionsrc_config;
        public string title_ionsrc_editor;
        public string title_ionsrc_test;
        public string title_log_graph;
        public string title_log_text;
        public string title_main_window;
        public string title_material_editor;
        public string title_plc_test;
        public string title_process_editor;
        public string title_vent_dialog;
        public string title_xtal_test;
        public string title_password_dialog;
        public string title_password_editor;
        public string plot_title_egun_power;
        public string plot_title_thick;
        public string plot_title_rate;
        public string plot_title_power;
        public string plot_title_gas;
        public string plot_title_vacuum;
        public string plot_title_temp;
        public string plot_xaxis_time;
        public string plot_yaxis_egun_power;
        public string plot_subset_egun_power;
        public string plot_title_main;
        public string plot_yaxis_deposit_thick;
        public string plot_yaxis_deposit_rate;
        public string plot_yaxis_gas_flow;
        public string plot_subset_deposit_thick;
        public string plot_subset_deposit_rate;
        public string plot_subset_gas_flow;
        public string plot_title_sub;
        public string plot_yaxis_vacuum;
        public string plot_yaxis_gas1_flow;
        public string plot_yaxis_gas2_flow;
        public string plot_yaxis_temp;
        public string plot_subset_vacuum;
        public string plot_subset_gas1_flow;
        public string plot_subset_gas2_flow;
        public string plot_subset_temp;
        public string button_ok;
        public string button_cancel;
        public string button_connect;
        public string button_disconnect;
        public string button_start;
        public string button_stop;
        public string button_reset;
        public string button_skip;
        public string button_previous_page;
        public string button_next_page;
        public string button_move_up;
        public string button_move_down;
        public string button_insert;
        public string button_add;
        public string button_modify;
        public string button_delete;
        public string button_open_new;
        public string button_open_file;
        public string button_open_exist;
        public string button_save;
        public string button_save_as;
        public string button_prev_layer;
        public string button_next_layer;
        public string button_pause;
        public string button_resume;
        public string button_give_up;
        public string button_send;
        public string button_final_thickness;
        public string button_thickness;
        public string button_rate;
        public string button_tooling;
        public string button_zratio;
        public string button_life;
        public string button_density;
        public string button_frequency;
        public string button_egun_power_on;
        public string button_egun_power_off;
        public string button_acc_on;
        public string button_fil_on;
        public string button_off;
        public string button_sweep;
        public string button_crucible;
        public string button_zero_power;
        public string button_set_power;
        public string button_set_program;
        public string button_gas1;
        public string button_gas2;
        public string button_gas3;
        public string button_gas4;
        public string button_beam_on;
        public string button_beam_off;
        public string button_discharge_voltage;
        public string button_discharge_current;
        public string button_emission_current;
        public string button_increase_power;
        public string button_decrease_power;
        public string button_increase_o2;
        public string button_decrease_o2;
        public string button_boat_s1_on;
        public string button_boat_s1_off;
        public string button_boat_s2_on;
        public string button_boat_s2_off;
        public string button_boat_s3_on;
        public string button_boat_s3_off;
        public string button_boat_s4_on;
        public string button_boat_s4_off;
        // Main window
        public string label_layer_no;
        public string label_layer_method;
        public string label_material;
        public string label_crucible_position;
        public string label_final_thickness;
        public string label_pump_time;
        public string label_thickness;
        public string label_rate;
        public string label_egun_power;
        public string label_egun_time;
        public string label_chamber_gas;
        public string label_chamber_vacuum_set;
        public string label_chamber_vacuum;
        public string label_chamber_temp;
        public string label_gas1;
        public string label_gas2;
        public string label_layer_deposit_time;
        public string label_total_deposit_time;
        public string label_deposit_source;
        public string label_sweep;
        public string label_xtal_life;
        public string label_xtal_position;
        public string label_rate_set;
        public string label_power_set;
        public string label_chamber_gas_set;
        public string label_current_thickness;
        public string label_current_power;
        public string label_current_rate;
        public string label_current_chamber_gas;
        public string label_layer_change_mode;
        // Check Pump Tiem
        public string label_vacuum_set;
        public string label_current_vacuum;
        public string label_vacuum_wait;
        public string label_pumptime_set;
        public string label_current_pumptime;
        public string label_pumptime_remain;
        public string label_gas1_flow;
        public string label_gas2_flow;
        public string label_anode_voltage;
        public string label_anode_current;
        public string label_discharge_current;
        public string label_discharge_voltage;
        public string label_emission_current;
        public string label_adjust_time;
        public string label_elapsed_time;
        public string label_count_down;
        public string label_xtal_life_current;
        public string label_xtal_life_min;
        public string label_filename;
        public string label_total_data;
        public string label_total_ratio;
        //public string label_chamber_temp;
        public string label_total_layers;
        public string label_ionsrc_delay;
        public string label_start_layer;
        public string label_zero_thickness;
        public string label_remain_thickness;
        public string label_material_count;
        public string label_material_name;
        public string label_command;
        public string label_value;
        public string label_soak_phase;
        public string label_soak_power;
        public string label_soak_time;
        public string label_vent_mode;
        public string label_plc;
        public string label_xtal;
        public string label_ionsrc;
        public string label_port_name;
        public string label_baud_rate;
        //public string label_egun_no;
        //public string label_ionsrc_no;
        public string label_config_start_vacuum;
        public string label_config_pumptime;
        public string label_config_xtal_life;
        public string label_config_stable_time;
        public string label_config_polycold_temp;
        public string label_config_rotate_speed;
        public string label_config_ionsrc_shutter_delay;
        public string label_config_optical_monitor;
        public string label_config_xtal_monitor;
        public string label_config_vent_mode;
        public string label_config_speed_check;
        public string label_config_vacuum_unit;
        public string label_config_o2_increment;
        public string label_config_vacuum_increment;
        public string label_config_egun_increment;
        public string label_config_o2_factor;
        public string label_config_egun_low_factor;
        public string label_config_egun_high_factor;
        public string label_config_boat_low_factor;
        public string label_config_boat_high_factor;
        public string label_config_egun_high_max;
        public string label_config_egun_high_min;
        public string label_config_egun_low_max;
        public string label_config_egun_low_min;
        public string label_config_boat_high_max;
        public string label_config_boat_high_min;
        public string label_config_boat_low_max;
        public string label_config_boat_low_min;
        public string label_password_confirm;
        public string label_password_input;
        public string label_password_new;
        public string label_password_old;
        public string column_layer_no;
        public string column_material;
        public string column_deposit_thick;
        public string column_tooling;
        public string column_layer_method;
        public string column_deposit_tolerance;
        public string column_monitor_position;
        public string column_crucible_position;
        public string column_egun_no;
        public string column_o2_method;
        public string column_vacuum_set;
        public string column_vacuum_wait;
        public string column_max_deposit_time;
        public string column_impact;
        public string column_ionsrc_no;
        public string column_gas1_flow;
        public string column_gas2_flow;
        public string column_discharge_current;
        public string column_discharge_voltage;
        public string column_emission_current;
        public string column_adjust_time;
        public string column_master_gas_channel;
        public string column_shutter_no;
        public string column_beam_off;
        public string column_tr1;
        public string column_ts1;
        public string column_tr2;
        public string column_ts2;
        public string column_tr3;
        public string column_ts3;
        public string column_pw1;
        public string column_pw2;
        public string column_pw3;
        public string column_sc1;
        public string column_sc2;
        public string column_sc3;
        public string column_deposit_source;
        public string column_masker;
        public string column_rate;
        public string column_density;
        public string column_zfactor;
        public string group_parameter1;
        public string group_parameter2;
        public string group_adjust_increment;
        public string group_adjust_factor;
        public string group_power_limit;
        public string device_plc;
        public string device_xtal;
        public string device_ionsrc;
        public string xtal_state_close;
        public string xtal_state_ready;
        public string xtal_state_idle;
        public string xtal_state_deposit;
        public string plc_state_close;
        public string plc_state_ready;
        public string plc_state_pumping;
        public string plc_state_idle;
        public string plc_state_deposit;
        public string plc_state_venting;
        public string ionsrc_state_close;
        public string ionsrc_state_ready;
        public string ionsrc_state_beam_on;
        public string process_state_initial;
        public string process_state_ready;
        public string process_state_pre_deposit;
        public string process_state_deposit;
        public string process_state_post_deposit;
        public string process_state_idle;
        public string process_state_paused;
        public string process_action_initial;
        public string process_action_check_pumptime;
        public string process_action_check_vacuum;
        public string process_action_open_o2valve;
        public string process_action_egun_poweron;
        public string process_action_control_crucible;
        public string process_action_control_masker;
        public string process_action_o2_presend;
        public string process_action_check_environment;
        public string process_action_control_gas;
        public string process_action_check_crucible;
        public string process_action_control_egun;
        public string process_action_control_xtal;
        public string process_action_control_ionsrc;
        public string process_action_open_shutter;
        public string process_action_in_deposit;
        public string process_action_close_shutter;
        public string process_action_egun_zero;
        public string process_action_ionsrc_beam_off;
        public string process_action_o2_zero;
        public string process_action_finish_layer;
        public string process_action_finish_all;
        public string process_action_close_o2valve;
        public string process_action_close_ionsrc;
        public string process_action_close_egun;
        public string process_action_final;
        public string info_material_name_empty;
        public string info_material_name_repeat;
        public string info_save_data_success;
        public string info_save_data_fail;
        public string info_material_input_error;
        public string info_layer_method_input_error;
        public string info_change_display_language;
        public string log_process_file;
        public string log_start_time;
        public string log_start_vacuum;
        public string log_current_vacuum;
        public string log_pump_time;
        public string log_total_ratio;
        public string log_chamber_temp;
        public string log_layer_number;
        public string log_layer_method;
        public string log_tooling;
        public string log_thickness_tolerance;
        public string log_final_thickness;
        public string log_crucible_position;
        public string log_rotate_speed;
        public string log_xtal_life;
        public string log_polycold_temp;
        public string log_manual_change_layer;
        public string log_deposit_stopped;
        public string log_deposit_stopped_time;
        public string log_deposit_finished;
        public string log_deposit_total_time;
        public string error_exceed_max_deposit_time;
        public string error_egun_shutter_not_open;
        public string error_egun_shutter_not_closed;
        public string error_boat_shutter_not_open;
        public string error_boat_shutter_not_closed;
        public string error_crystal_fail;
        public string error_exceed_max_power;
        public string error_ionsrc_fail;
        public string error_depposit_rate_abnormal;
        public string error_rotate_speed_abnormal;
        public string error_polycold_temp_abnormal;
        public string error_chamber_temp_abnormal;
    }

    public struct Array
    {
        public List<string> layer_method;
        public List<string> gun_list;
        public List<string> vent_mode;
        public List<string> control_mode;
        public List<string> baud_rate;
        public List<string> log_column_list;
    }

    public static class Resource
    {
        public static readonly string BASE_DIR = "D:\\LP\\";
        public static readonly string CONFIG_DIR = BASE_DIR + "config\\";
        public static readonly string LOG_DIR = BASE_DIR + "log\\";
        public static readonly string PROCESS_DIR = BASE_DIR + "process\\";
        public static readonly string DATA_DIR = BASE_DIR + "data\\";

        public static Text TextString;
        public static Array TextArray;
        private static Locale Language = Locale.Default;
        private static Dictionary<string, string> StringMap;
        private static Dictionary<string, List<string>> StringArrayMap;
        private static readonly string RESOURCE_DIR = BASE_DIR + "resources\\";

        static Resource()
        {
            StringMap = new Dictionary<string, string>();
            StringArrayMap = new Dictionary<string, List<string>>();
            ReadTextFile();
            InitText();
        }

        private static void ReadTextFile()
        {
            string file;
            if (Language == Locale.en_US)
            {
                file = RESOURCE_DIR + "values\\en_US\\StringResources.xaml";
            }
            else if (Language == Locale.zh_CN)
            {
                file = RESOURCE_DIR + "values\\zh_CN\\StringResources.xaml";
            }
            else if (Language == Locale.zh_TW)
            {
                file = RESOURCE_DIR + "values\\zh_TW\\StringResources.xaml"; ;
            }
            else if (Language == Locale.Default)
            {
                file = RESOURCE_DIR + "values\\default\\StringResources.xaml"; ;
            }
            else
            {
                file = RESOURCE_DIR + "values\\default\\StringResources.xaml"; ;
            }

            using (var fs = new FileStream(file, FileMode.Open)) //20241008 added by chiao: to correct the language display problem
            {
                System.Windows.ResourceDictionary dic =
                    (System.Windows.ResourceDictionary)System.Windows.Markup.XamlReader.Load(fs);
                App.Current.Resources.MergedDictionaries.Add(dic);
            }
        }

        private static void ReadString(XmlReader reader)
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

        private static void ReadStringArray(XmlReader reader)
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

        private static void InitText()
        {
            StringMap.TryGetValue("info_choose_process_file", out TextString.info_choose_process_file);
            StringMap.TryGetValue("menu_file", out TextString.menu_file);
            StringMap.TryGetValue("menu_file_new", out TextString.menu_file_new);
            StringMap.TryGetValue("menu_file_open", out TextString.menu_file_open);
            StringMap.TryGetValue("menu_file_log", out TextString.menu_file_log);
            StringMap.TryGetValue("menu_file_close", out TextString.menu_file_close);
            StringMap.TryGetValue("menu_file_port", out TextString.menu_file_port);
            StringMap.TryGetValue("menu_file_exit", out TextString.menu_file_exit);
            StringMap.TryGetValue("menu_deposit", out TextString.menu_deposit);
            StringMap.TryGetValue("menu_deposit_start", out TextString.menu_deposit_start);
            StringMap.TryGetValue("menu_deposit_restart", out TextString.menu_deposit_restart);
            StringMap.TryGetValue("menu_deposit_skip", out TextString.menu_deposit_skip);
            StringMap.TryGetValue("menu_deposit_stop", out TextString.menu_deposit_stop);
            StringMap.TryGetValue("menu_edit", out TextString.menu_edit);
            StringMap.TryGetValue("menu_edit_config", out TextString.menu_edit_config);
            StringMap.TryGetValue("menu_edit_process", out TextString.menu_edit_process);
            StringMap.TryGetValue("menu_edit_egun", out TextString.menu_edit_egun);
            StringMap.TryGetValue("menu_edit_ionsrc", out TextString.menu_edit_ionsrc);
            StringMap.TryGetValue("menu_edit_material", out TextString.menu_edit_material);
            StringMap.TryGetValue("menu_test", out TextString.menu_test);
            StringMap.TryGetValue("menu_test_xtal", out TextString.menu_test_xtal);
            StringMap.TryGetValue("menu_test_plc", out TextString.menu_test_plc);
            StringMap.TryGetValue("menu_test_ionsrc", out TextString.menu_test_ionsrc);
            StringMap.TryGetValue("menu_language", out TextString.menu_language);
            StringMap.TryGetValue("menu_language_en_us", out TextString.menu_language_en_us);
            StringMap.TryGetValue("menu_language_zh_tw", out TextString.menu_language_zh_tw);
            StringMap.TryGetValue("title_alarm_dialog", out TextString.title_alarm_dialog);
            StringMap.TryGetValue("title_check_pump_time", out TextString.title_check_pump_time);
            StringMap.TryGetValue("title_check_xtal_life", out TextString.title_check_xtal_life);
            StringMap.TryGetValue("title_comport_setting", out TextString.title_comport_setting);
            StringMap.TryGetValue("title_config_editor", out TextString.title_config_editor);
            StringMap.TryGetValue("title_deposit_restart", out TextString.title_deposit_restart);
            StringMap.TryGetValue("title_egun_editor", out TextString.title_egun_editor);
            StringMap.TryGetValue("title_egun_power", out TextString.title_egun_power);
            StringMap.TryGetValue("title_finish_dialog", out TextString.title_finish_dialog);
            StringMap.TryGetValue("title_ionsrc_config", out TextString.title_ionsrc_config);
            StringMap.TryGetValue("title_ionsrc_editor", out TextString.title_ionsrc_editor);
            StringMap.TryGetValue("title_ionsrc_test", out TextString.title_ionsrc_test);
            StringMap.TryGetValue("title_log_graph", out TextString.title_log_graph);
            StringMap.TryGetValue("title_log_text", out TextString.title_log_text);
            StringMap.TryGetValue("title_main_window", out TextString.title_main_window);
            StringMap.TryGetValue("title_material_editor", out TextString.title_material_editor);
            StringMap.TryGetValue("title_plc_test", out TextString.title_plc_test);
            StringMap.TryGetValue("title_process_editor", out TextString.title_process_editor);
            StringMap.TryGetValue("title_vent_dialog", out TextString.title_vent_dialog);
            StringMap.TryGetValue("title_xtal_test", out TextString.title_xtal_test);
            StringMap.TryGetValue("title_password_dialog", out TextString.title_password_dialog);
            StringMap.TryGetValue("title_password_editor", out TextString.title_password_editor);
            StringMap.TryGetValue("plot_title_egun_power", out TextString.plot_title_egun_power);
            StringMap.TryGetValue("plot_title_thick", out TextString.plot_title_thick);
            StringMap.TryGetValue("plot_title_power", out TextString.plot_title_power);
            StringMap.TryGetValue("plot_title_rate", out TextString.plot_title_rate);
            StringMap.TryGetValue("plot_title_gas", out TextString.plot_title_gas);
            StringMap.TryGetValue("plot_title_vacuum", out TextString.plot_title_vacuum);
            StringMap.TryGetValue("plot_title_temp", out TextString.plot_title_temp);
            StringMap.TryGetValue("plot_xaxis_time", out TextString.plot_xaxis_time);
            StringMap.TryGetValue("plot_yaxis_egun_power", out TextString.plot_yaxis_egun_power);
            StringMap.TryGetValue("plot_subset_egun_power", out TextString.plot_subset_egun_power);
            StringMap.TryGetValue("plot_title_main", out TextString.plot_title_main);
            StringMap.TryGetValue("plot_yaxis_deposit_thick", out TextString.plot_yaxis_deposit_thick);
            StringMap.TryGetValue("plot_yaxis_deposit_rate", out TextString.plot_yaxis_deposit_rate);
            StringMap.TryGetValue("plot_yaxis_gas_flow", out TextString.plot_yaxis_gas_flow);
            StringMap.TryGetValue("plot_subset_deposit_thick", out TextString.plot_subset_deposit_thick);
            StringMap.TryGetValue("plot_subset_deposit_rate", out TextString.plot_subset_deposit_rate);
            StringMap.TryGetValue("plot_subset_gas_flow", out TextString.plot_subset_gas_flow);
            StringMap.TryGetValue("plot_title_sub", out TextString.plot_title_sub);
            StringMap.TryGetValue("plot_yaxis_vacuum", out TextString.plot_yaxis_vacuum);
            StringMap.TryGetValue("plot_yaxis_gas1_flow", out TextString.plot_yaxis_gas1_flow);
            StringMap.TryGetValue("plot_yaxis_gas2_flow", out TextString.plot_yaxis_gas2_flow);
            StringMap.TryGetValue("plot_yaxis_temp", out TextString.plot_yaxis_temp);
            StringMap.TryGetValue("plot_subset_vacuum", out TextString.plot_subset_vacuum);
            StringMap.TryGetValue("plot_subset_gas1_flow", out TextString.plot_subset_gas1_flow);
            StringMap.TryGetValue("plot_subset_gas2_flow", out TextString.plot_subset_gas2_flow);
            StringMap.TryGetValue("plot_subset_temp", out TextString.plot_subset_temp);
            StringMap.TryGetValue("button_ok", out TextString.button_ok);
            StringMap.TryGetValue("button_cancel", out TextString.button_cancel);
            StringMap.TryGetValue("button_connect", out TextString.button_connect);
            StringMap.TryGetValue("button_disconnect", out TextString.button_disconnect);
            StringMap.TryGetValue("button_start", out TextString.button_start);
            StringMap.TryGetValue("button_stop", out TextString.button_stop);
            StringMap.TryGetValue("button_reset", out TextString.button_reset);
            StringMap.TryGetValue("button_skip", out TextString.button_skip);
            StringMap.TryGetValue("button_previous_page", out TextString.button_previous_page);
            StringMap.TryGetValue("button_next_page", out TextString.button_next_page);
            StringMap.TryGetValue("button_move_up", out TextString.button_move_up);
            StringMap.TryGetValue("button_move_down", out TextString.button_move_down);
            StringMap.TryGetValue("button_insert", out TextString.button_insert);
            StringMap.TryGetValue("button_add", out TextString.button_add);
            StringMap.TryGetValue("button_modify", out TextString.button_modify);
            StringMap.TryGetValue("button_delete", out TextString.button_delete);
            StringMap.TryGetValue("button_open_new", out TextString.button_open_new);
            StringMap.TryGetValue("button_open_file", out TextString.button_open_file);
            StringMap.TryGetValue("button_open_exist", out TextString.button_open_exist);
            StringMap.TryGetValue("button_save", out TextString.button_save);
            StringMap.TryGetValue("button_save_as", out TextString.button_save_as);
            StringMap.TryGetValue("button_prev_layer", out TextString.button_prev_layer);
            StringMap.TryGetValue("button_next_layer", out TextString.button_next_layer);
            StringMap.TryGetValue("button_pause", out TextString.button_pause);
            StringMap.TryGetValue("button_resume", out TextString.button_resume);
            StringMap.TryGetValue("button_give_up", out TextString.button_give_up);
            StringMap.TryGetValue("button_send", out TextString.button_send);
            StringMap.TryGetValue("button_final_thickness", out TextString.button_final_thickness);
            StringMap.TryGetValue("button_thickness", out TextString.button_thickness);
            StringMap.TryGetValue("button_rate", out TextString.button_rate);
            StringMap.TryGetValue("button_tooling", out TextString.button_tooling);
            StringMap.TryGetValue("button_zratio", out TextString.button_zratio);
            StringMap.TryGetValue("button_life", out TextString.button_life);
            StringMap.TryGetValue("button_density", out TextString.button_density);
            StringMap.TryGetValue("button_frequency", out TextString.button_frequency);
            StringMap.TryGetValue("button_egun_power_on", out TextString.button_egun_power_on);
            StringMap.TryGetValue("button_egun_power_off", out TextString.button_egun_power_off);
            StringMap.TryGetValue("button_acc_on", out TextString.button_acc_on);
            StringMap.TryGetValue("button_fil_on", out TextString.button_fil_on);
            StringMap.TryGetValue("button_off", out TextString.button_off);
            StringMap.TryGetValue("button_sweep", out TextString.button_sweep);
            StringMap.TryGetValue("button_crucible", out TextString.button_crucible);
            StringMap.TryGetValue("button_zero_power", out TextString.button_zero_power);
            StringMap.TryGetValue("button_set_power", out TextString.button_set_power);
            StringMap.TryGetValue("button_set_program", out TextString.button_set_program);
            StringMap.TryGetValue("button_gas1", out TextString.button_gas1);
            StringMap.TryGetValue("button_gas2", out TextString.button_gas2);
            StringMap.TryGetValue("button_gas3", out TextString.button_gas3);
            StringMap.TryGetValue("button_gas4", out TextString.button_gas4);
            StringMap.TryGetValue("button_beam_on", out TextString.button_beam_on);
            StringMap.TryGetValue("button_beam_off", out TextString.button_beam_off);
            StringMap.TryGetValue("button_discharge_voltage", out TextString.button_discharge_voltage);
            StringMap.TryGetValue("button_discharge_current", out TextString.button_discharge_current);
            StringMap.TryGetValue("button_emission_current", out TextString.button_emission_current);
            StringMap.TryGetValue("button_increase_power", out TextString.button_increase_power);
            StringMap.TryGetValue("button_decrease_power", out TextString.button_decrease_power);
            StringMap.TryGetValue("button_increase_o2", out TextString.button_increase_o2);
            StringMap.TryGetValue("button_decrease_o2", out TextString.button_decrease_o2);
            StringMap.TryGetValue("button_boat_s1_on", out TextString.button_boat_s1_on);
            StringMap.TryGetValue("button_boat_s1_off", out TextString.button_boat_s1_off);
            StringMap.TryGetValue("button_boat_s2_on", out TextString.button_boat_s2_on);
            StringMap.TryGetValue("button_boat_s2_off", out TextString.button_boat_s2_off);
            StringMap.TryGetValue("button_boat_s3_on", out TextString.button_boat_s3_on);
            StringMap.TryGetValue("button_boat_s3_off", out TextString.button_boat_s3_off);
            StringMap.TryGetValue("button_boat_s4_on", out TextString.button_boat_s4_on);
            StringMap.TryGetValue("button_boat_s4_off", out TextString.button_boat_s4_off);
            StringMap.TryGetValue("label_layer_no", out TextString.label_layer_no);
            StringMap.TryGetValue("label_layer_method", out TextString.label_layer_method);
            StringMap.TryGetValue("label_layer_material", out TextString.label_material);
            StringMap.TryGetValue("label_crucible_position", out TextString.label_crucible_position);
            StringMap.TryGetValue("label_final_thickness", out TextString.label_final_thickness);
            StringMap.TryGetValue("label_pump_time", out TextString.label_pump_time);
            StringMap.TryGetValue("label_thickness", out TextString.label_thickness);
            StringMap.TryGetValue("label_rate", out TextString.label_rate);
            StringMap.TryGetValue("label_egun_power", out TextString.label_egun_power);
            StringMap.TryGetValue("label_egun_time", out TextString.label_egun_time);
            StringMap.TryGetValue("label_chamber_gas", out TextString.label_chamber_gas);
            StringMap.TryGetValue("label_chamber_vacuum_set", out TextString.label_chamber_vacuum_set);
            StringMap.TryGetValue("label_chamber_vacuum", out TextString.label_chamber_vacuum);
            StringMap.TryGetValue("label_chamber_temp", out TextString.label_chamber_temp);
            StringMap.TryGetValue("label_gas1", out TextString.label_gas1);
            StringMap.TryGetValue("label_gas2", out TextString.label_gas2);
            StringMap.TryGetValue("label_layer_deposit_time", out TextString.label_layer_deposit_time);
            StringMap.TryGetValue("label_total_deposit_time", out TextString.label_total_deposit_time);
            StringMap.TryGetValue("label_deposit_source", out TextString.label_deposit_source);
            StringMap.TryGetValue("label_sweep", out TextString.label_sweep);
            StringMap.TryGetValue("label_xtal_life", out TextString.label_xtal_life);
            StringMap.TryGetValue("label_xtal_position", out TextString.label_xtal_position);
            StringMap.TryGetValue("label_rate_set", out TextString.label_rate_set);
            StringMap.TryGetValue("label_power_set", out TextString.label_power_set);
            StringMap.TryGetValue("label_chamber_gas_set", out TextString.label_chamber_gas_set);
            StringMap.TryGetValue("label_current_thickness", out TextString.label_current_thickness);
            StringMap.TryGetValue("label_current_power", out TextString.label_current_power);
            StringMap.TryGetValue("label_current_rate", out TextString.label_current_rate);
            StringMap.TryGetValue("label_current_chamber_gas", out TextString.label_current_chamber_gas);
            StringMap.TryGetValue("label_layer_change_mode", out TextString.label_layer_change_mode);
            StringMap.TryGetValue("label_vacuum_set", out TextString.label_vacuum_set);
            StringMap.TryGetValue("label_current_vacuum", out TextString.label_current_vacuum);
            StringMap.TryGetValue("label_vacuum_wait", out TextString.label_vacuum_wait);
            StringMap.TryGetValue("label_pumptime_set", out TextString.label_pumptime_set);
            StringMap.TryGetValue("label_current_pumptime", out TextString.label_current_pumptime);
            StringMap.TryGetValue("label_pumptime_remain", out TextString.label_pumptime_remain);
            StringMap.TryGetValue("label_gas1_flow", out TextString.label_gas1_flow);
            StringMap.TryGetValue("label_gas2_flow", out TextString.label_gas2_flow);
            StringMap.TryGetValue("label_anode_voltage", out TextString.label_anode_voltage);
            StringMap.TryGetValue("label_anode_current", out TextString.label_anode_current);
            StringMap.TryGetValue("label_discharge_current", out TextString.label_discharge_current);
            StringMap.TryGetValue("label_discharge_voltage", out TextString.label_discharge_voltage);
            StringMap.TryGetValue("label_emission_current", out TextString.label_emission_current);
            StringMap.TryGetValue("label_adjust_time", out TextString.label_adjust_time);
            StringMap.TryGetValue("label_elapsed_time", out TextString.label_elapsed_time);
            StringMap.TryGetValue("label_count_down", out TextString.label_count_down);
            StringMap.TryGetValue("label_xtal_life_current", out TextString.label_xtal_life_current);
            StringMap.TryGetValue("label_xtal_life_min", out TextString.label_xtal_life_min);
            StringMap.TryGetValue("label_filename", out TextString.label_filename);
            StringMap.TryGetValue("label_total_data", out TextString.label_total_data);
            StringMap.TryGetValue("label_total_ratio", out TextString.label_total_ratio);
            //StringMap.TryGetValue("label_chamber_temp", out TextString.label_chamber_temp);
            StringMap.TryGetValue("label_total_layers", out TextString.label_total_layers);
            StringMap.TryGetValue("label_ionsrc_delay", out TextString.label_ionsrc_delay);
            StringMap.TryGetValue("label_start_layer", out TextString.label_start_layer);
            StringMap.TryGetValue("label_zero_thickness", out TextString.label_zero_thickness);
            StringMap.TryGetValue("label_remain_thickness", out TextString.label_remain_thickness);
            StringMap.TryGetValue("label_material_count", out TextString.label_material_count);
            StringMap.TryGetValue("label_material_name", out TextString.label_material_name);
            StringMap.TryGetValue("label_command", out TextString.label_command);
            StringMap.TryGetValue("label_value", out TextString.label_value);
            StringMap.TryGetValue("label_soak_phase", out TextString.label_soak_phase);
            StringMap.TryGetValue("label_soak_power", out TextString.label_soak_power);
            StringMap.TryGetValue("label_soak_time", out TextString.label_soak_time);
            StringMap.TryGetValue("label_vent_mode", out TextString.label_vent_mode);
            StringMap.TryGetValue("label_plc", out TextString.label_plc);
            StringMap.TryGetValue("label_xtal", out TextString.label_xtal);
            StringMap.TryGetValue("label_ionsrc", out TextString.label_ionsrc);
            StringMap.TryGetValue("label_port_name", out TextString.label_port_name);
            StringMap.TryGetValue("label_baud_rate", out TextString.label_baud_rate);
            //StringMap.TryGetValue("label_egun_no", out TextString.label_egun_no);
            //StringMap.TryGetValue("label_ionsrc_no", out TextString.label_ionsrc_no);
            StringMap.TryGetValue("label_config_start_vacuum", out TextString.label_config_start_vacuum);
            StringMap.TryGetValue("label_config_pumptime", out TextString.label_config_pumptime);
            StringMap.TryGetValue("label_config_xtal_life", out TextString.label_config_xtal_life);
            StringMap.TryGetValue("label_config_stable_time", out TextString.label_config_stable_time);
            StringMap.TryGetValue("label_config_polycold_temp", out TextString.label_config_polycold_temp);
            StringMap.TryGetValue("label_config_rotate_speed", out TextString.label_config_rotate_speed);
            StringMap.TryGetValue("label_config_ionsrc_shutter_delay", out TextString.label_config_ionsrc_shutter_delay);
            StringMap.TryGetValue("label_config_optical_monitor", out TextString.label_config_optical_monitor);
            StringMap.TryGetValue("label_config_xtal_monitor", out TextString.label_config_xtal_monitor);
            StringMap.TryGetValue("label_config_vent_mode", out TextString.label_config_vent_mode);
            StringMap.TryGetValue("label_config_speed_check", out TextString.label_config_speed_check);
            StringMap.TryGetValue("label_config_vacuum_unit", out TextString.label_config_vacuum_unit);
            StringMap.TryGetValue("label_config_o2_increment", out TextString.label_config_o2_increment);
            StringMap.TryGetValue("label_config_vacuum_increment", out TextString.label_config_vacuum_increment);
            StringMap.TryGetValue("label_config_egun_increment", out TextString.label_config_egun_increment);
            StringMap.TryGetValue("label_config_o2_factor", out TextString.label_config_o2_factor);
            StringMap.TryGetValue("label_config_egun_low_factor", out TextString.label_config_egun_low_factor);
            StringMap.TryGetValue("label_config_egun_high_factor", out TextString.label_config_egun_high_factor);
            StringMap.TryGetValue("label_config_boat_low_factor", out TextString.label_config_boat_low_factor);
            StringMap.TryGetValue("label_config_boat_high_factor", out TextString.label_config_boat_high_factor);
            StringMap.TryGetValue("label_config_egun_high_max", out TextString.label_config_egun_high_max);
            StringMap.TryGetValue("label_config_egun_high_min", out TextString.label_config_egun_high_min);
            StringMap.TryGetValue("label_config_egun_low_max", out TextString.label_config_egun_low_max);
            StringMap.TryGetValue("label_config_egun_low_min", out TextString.label_config_egun_low_min);
            StringMap.TryGetValue("label_config_boat_high_max", out TextString.label_config_boat_high_max);
            StringMap.TryGetValue("label_config_boat_high_min", out TextString.label_config_boat_high_min);
            StringMap.TryGetValue("label_config_boat_low_max", out TextString.label_config_boat_low_max);
            StringMap.TryGetValue("label_config_boat_low_min", out TextString.label_config_boat_low_min);
            StringMap.TryGetValue("label_password_confirm", out TextString.label_password_confirm);
            StringMap.TryGetValue("label_password_input", out TextString.label_password_input);
            StringMap.TryGetValue("label_password_new", out TextString.label_password_new);
            StringMap.TryGetValue("label_password_old", out TextString.label_password_old);
            StringMap.TryGetValue("column_layer_no", out TextString.column_layer_no);
            StringMap.TryGetValue("column_material", out TextString.column_material);
            StringMap.TryGetValue("column_deposit_thick", out TextString.column_deposit_thick);
            StringMap.TryGetValue("column_tooling", out TextString.column_tooling);
            StringMap.TryGetValue("column_layer_method", out TextString.column_layer_method);
            StringMap.TryGetValue("column_deposit_tolerance", out TextString.column_deposit_tolerance);
            StringMap.TryGetValue("column_monitor_position", out TextString.column_monitor_position);
            StringMap.TryGetValue("column_crucible_position", out TextString.column_crucible_position);
            StringMap.TryGetValue("column_egun_no", out TextString.column_egun_no);
            StringMap.TryGetValue("column_o2_method", out TextString.column_o2_method);
            StringMap.TryGetValue("column_vacuum_set", out TextString.column_vacuum_set);
            StringMap.TryGetValue("column_vacuum_wait", out TextString.column_vacuum_wait);
            StringMap.TryGetValue("column_max_deposit_time", out TextString.column_max_deposit_time);
            StringMap.TryGetValue("column_impact", out TextString.column_impact);
            StringMap.TryGetValue("column_ionsrc_no", out TextString.column_ionsrc_no);
            StringMap.TryGetValue("column_gas1_flow", out TextString.column_gas1_flow);
            StringMap.TryGetValue("column_gas2_flow", out TextString.column_gas2_flow);
            StringMap.TryGetValue("column_discharge_current", out TextString.column_discharge_current);
            StringMap.TryGetValue("column_discharge_voltage", out TextString.column_discharge_voltage);
            StringMap.TryGetValue("column_emission_current", out TextString.column_emission_current);
            StringMap.TryGetValue("column_adjust_time", out TextString.column_adjust_time);
            StringMap.TryGetValue("column_master_gas_channel", out TextString.column_master_gas_channel);
            StringMap.TryGetValue("column_shutter_no", out TextString.column_shutter_no);
            StringMap.TryGetValue("column_beam_off", out TextString.column_beam_off);
            StringMap.TryGetValue("column_tr1", out TextString.column_tr1);
            StringMap.TryGetValue("column_ts1", out TextString.column_ts1);
            StringMap.TryGetValue("column_tr2", out TextString.column_tr2);
            StringMap.TryGetValue("column_ts2", out TextString.column_ts2);
            StringMap.TryGetValue("column_tr3", out TextString.column_tr3);
            StringMap.TryGetValue("column_ts3", out TextString.column_ts3);
            StringMap.TryGetValue("column_pw1", out TextString.column_pw1);
            StringMap.TryGetValue("column_pw2", out TextString.column_pw2);
            StringMap.TryGetValue("column_pw3", out TextString.column_pw3);
            StringMap.TryGetValue("column_sc1", out TextString.column_sc1);
            StringMap.TryGetValue("column_sc2", out TextString.column_sc2);
            StringMap.TryGetValue("column_sc3", out TextString.column_sc3);
            StringMap.TryGetValue("column_deposit_source", out TextString.column_deposit_source);
            StringMap.TryGetValue("column_masker", out TextString.column_masker);
            StringMap.TryGetValue("column_rate", out TextString.column_rate);
            StringMap.TryGetValue("column_density", out TextString.column_density);
            StringMap.TryGetValue("column_zfactor", out TextString.column_zfactor);
            StringMap.TryGetValue("group_parameter1", out TextString.group_parameter1);
            StringMap.TryGetValue("group_parameter2", out TextString.group_parameter2);
            StringMap.TryGetValue("group_adjust_increment", out TextString.group_adjust_increment);
            StringMap.TryGetValue("group_adjust_factor", out TextString.group_adjust_factor);
            StringMap.TryGetValue("group_power_limit", out TextString.group_power_limit);
            StringMap.TryGetValue("device_plc", out TextString.device_plc);
            StringMap.TryGetValue("device_xtal", out TextString.device_xtal);
            StringMap.TryGetValue("device_ionsrc", out TextString.device_ionsrc);
            StringMap.TryGetValue("xtal_state_close", out TextString.xtal_state_close);
            StringMap.TryGetValue("xtal_state_ready", out TextString.xtal_state_ready);
            StringMap.TryGetValue("xtal_state_idle", out TextString.xtal_state_idle);
            StringMap.TryGetValue("xtal_state_deposit", out TextString.xtal_state_deposit);
            StringMap.TryGetValue("plc_state_close", out TextString.plc_state_close);
            StringMap.TryGetValue("plc_state_ready", out TextString.plc_state_ready);
            StringMap.TryGetValue("plc_state_pumping", out TextString.plc_state_pumping);
            StringMap.TryGetValue("plc_state_idle", out TextString.plc_state_idle);
            StringMap.TryGetValue("plc_state_deposit", out TextString.plc_state_deposit);
            StringMap.TryGetValue("plc_state_venting", out TextString.plc_state_venting);
            StringMap.TryGetValue("ionsrc_state_close", out TextString.ionsrc_state_close);
            StringMap.TryGetValue("ionsrc_state_ready", out TextString.ionsrc_state_ready);
            StringMap.TryGetValue("ionsrc_state_beam_on", out TextString.ionsrc_state_beam_on);
            StringMap.TryGetValue("process_state_initial", out TextString.process_state_initial);
            StringMap.TryGetValue("process_state_ready", out TextString.process_state_ready);
            StringMap.TryGetValue("process_state_pre_deposit", out TextString.process_state_pre_deposit);
            StringMap.TryGetValue("process_state_deposit", out TextString.process_state_deposit);
            StringMap.TryGetValue("process_state_post_deposit", out TextString.process_state_post_deposit);
            StringMap.TryGetValue("process_state_idle", out TextString.process_state_idle);
            StringMap.TryGetValue("process_state_paused", out TextString.process_state_paused);
            StringMap.TryGetValue("process_action_initial", out TextString.process_action_initial);
            StringMap.TryGetValue("process_action_check_pumptime", out TextString.process_action_check_pumptime);
            StringMap.TryGetValue("process_action_check_vacuum", out TextString.process_action_check_vacuum);
            StringMap.TryGetValue("process_action_open_o2valve", out TextString.process_action_open_o2valve);
            StringMap.TryGetValue("process_action_egun_poweron", out TextString.process_action_egun_poweron);
            StringMap.TryGetValue("process_action_control_crucible", out TextString.process_action_control_crucible);
            StringMap.TryGetValue("process_action_control_masker", out TextString.process_action_control_masker);
            StringMap.TryGetValue("process_action_o2_presend", out TextString.process_action_o2_presend);
            StringMap.TryGetValue("process_action_check_environment", out TextString.process_action_check_environment);
            StringMap.TryGetValue("process_action_control_gas", out TextString.process_action_control_gas);
            StringMap.TryGetValue("process_action_check_crucible", out TextString.process_action_check_crucible);
            StringMap.TryGetValue("process_action_control_egun", out TextString.process_action_control_egun);
            StringMap.TryGetValue("process_action_control_xtal", out TextString.process_action_control_xtal);
            StringMap.TryGetValue("process_action_control_ionsrc", out TextString.process_action_control_ionsrc);
            StringMap.TryGetValue("process_action_open_shutter", out TextString.process_action_open_shutter);
            StringMap.TryGetValue("process_action_in_deposit", out TextString.process_action_in_deposit);
            StringMap.TryGetValue("process_action_close_shutter", out TextString.process_action_close_shutter);
            StringMap.TryGetValue("process_action_egun_zero", out TextString.process_action_egun_zero);
            StringMap.TryGetValue("process_action_ionsrc_beam_off", out TextString.process_action_ionsrc_beam_off);
            StringMap.TryGetValue("process_action_o2_zero", out TextString.process_action_o2_zero);
            StringMap.TryGetValue("process_action_finish_layer", out TextString.process_action_finish_layer);
            StringMap.TryGetValue("process_action_finish_all", out TextString.process_action_finish_all);
            StringMap.TryGetValue("process_action_close_o2valve", out TextString.process_action_close_o2valve);
            StringMap.TryGetValue("process_action_close_ionsrc", out TextString.process_action_close_ionsrc);
            StringMap.TryGetValue("process_action_close_egun", out TextString.process_action_close_egun);
            StringMap.TryGetValue("process_action_final", out TextString.process_action_final);
            StringMap.TryGetValue("info_material_name_empty", out TextString.info_material_name_empty);
            StringMap.TryGetValue("info_material_name_repeat", out TextString.info_material_name_repeat);
            StringMap.TryGetValue("info_save_data_success", out TextString.info_save_data_success);
            StringMap.TryGetValue("info_save_data_fail", out TextString.info_save_data_fail);
            StringMap.TryGetValue("info_material_input_error", out TextString.info_material_input_error);
            StringMap.TryGetValue("info_layer_method_input_error", out TextString.info_layer_method_input_error);
            StringMap.TryGetValue("info_change_display_language",out TextString.info_change_display_language);
            StringMap.TryGetValue("log_process_file", out TextString.log_process_file);
            StringMap.TryGetValue("log_start_time", out TextString.log_start_time);
            StringMap.TryGetValue("log_start_vacuum", out TextString.log_start_vacuum);
            StringMap.TryGetValue("log_current_vacuum", out TextString.log_current_vacuum);
            StringMap.TryGetValue("log_pump_time", out TextString.log_pump_time);
            StringMap.TryGetValue("log_total_ratio", out TextString.log_total_ratio);
            StringMap.TryGetValue("log_chamber_temp", out TextString.log_chamber_temp);
            StringMap.TryGetValue("log_layer_number", out TextString.log_layer_number);
            StringMap.TryGetValue("log_layer_method", out TextString.log_layer_method);
            StringMap.TryGetValue("log_tooling", out TextString.log_tooling);
            StringMap.TryGetValue("log_thickness_tolerance", out TextString.log_thickness_tolerance);
            StringMap.TryGetValue("log_final_thickness", out TextString.log_final_thickness);
            StringMap.TryGetValue("log_crucible_position", out TextString.log_crucible_position);
            StringMap.TryGetValue("log_rotate_speed", out TextString.log_rotate_speed);
            StringMap.TryGetValue("log_xtal_life", out TextString.log_xtal_life);
            StringMap.TryGetValue("log_polycold_temp", out TextString.log_polycold_temp);
            StringMap.TryGetValue("log_manual_change_layer", out TextString.log_manual_change_layer);
            StringMap.TryGetValue("log_deposit_stopped", out TextString.log_deposit_stopped);
            StringMap.TryGetValue("log_deposit_stopped_time", out TextString.log_deposit_stopped_time);
            StringMap.TryGetValue("log_deposit_finished", out TextString.log_deposit_finished);
            StringMap.TryGetValue("log_deposit_total_time", out TextString.log_deposit_total_time);
            StringMap.TryGetValue("error_exceed_max_deposit_time", out TextString.error_exceed_max_deposit_time);
            StringMap.TryGetValue("error_egun_shutter_not_open", out TextString.error_egun_shutter_not_open);
            StringMap.TryGetValue("error_egun_shutter_not_closed", out TextString.error_egun_shutter_not_closed);
            StringMap.TryGetValue("error_boat_shutter_not_open", out TextString.error_boat_shutter_not_open);
            StringMap.TryGetValue("error_boat_shutter_not_closed", out TextString.error_boat_shutter_not_closed);
            StringMap.TryGetValue("error_crystal_fail", out TextString.error_crystal_fail);
            StringMap.TryGetValue("error_exceed_max_power", out TextString.error_exceed_max_power);
            StringMap.TryGetValue("error_ionsrc_fail", out TextString.error_ionsrc_fail);
            StringMap.TryGetValue("error_deposit_rate_abnormal", out TextString.error_depposit_rate_abnormal);
            StringMap.TryGetValue("error_rotate_speed_abnormal", out TextString.error_rotate_speed_abnormal);
            StringMap.TryGetValue("error_polycold_temp_abnormal", out TextString.error_polycold_temp_abnormal);
            StringMap.TryGetValue("error_chamber_temp_abnormal", out TextString.error_chamber_temp_abnormal);

            
            StringArrayMap.TryGetValue("layer_method", out TextArray.layer_method);
            StringArrayMap.TryGetValue("gun_list", out TextArray.gun_list);
            StringArrayMap.TryGetValue("vent_mode", out TextArray.vent_mode);
            StringArrayMap.TryGetValue("control_mode", out TextArray.control_mode);
            StringArrayMap.TryGetValue("baud_rate", out TextArray.baud_rate);
            StringArrayMap.TryGetValue("log_column_list", out TextArray.log_column_list);
        }

        public static void SetLocale(Locale lang)
        {
            Language = lang;
            StringMap = new Dictionary<string, string>();
            StringArrayMap = new Dictionary<string, List<string>>();
            ReadTextFile();
            InitText();
        }
    }
}
