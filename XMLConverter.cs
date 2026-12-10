using System;
using System.Text;
using System.Windows.Forms;

namespace FLNotePad
{
    public partial class XMLConverter : Form
    {
        public XMLConverter()
        {
            InitializeComponent();
            shipTypeSelector();
        }

        private static string EscapeXmlText(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            return input
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        /// <summary>
        /// Converts a full filesystem path into a Freelancer DATA-relative path
        /// (e.g. "ships\...\ship.cmp") regardless of install directory.
        /// </summary>
        private static string NormalizeFreelancerDataPath(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return string.Empty;
            }

            string normalized = rawPath.Trim().Replace('/', '\\');
            const string dataMarker = @"\data\";
            int idx = normalized.IndexOf(dataMarker, StringComparison.OrdinalIgnoreCase);

            if (idx >= 0)
            {
                return normalized.Substring(idx + dataMarker.Length);
            }

            return normalized;
        }

        private static int GetMaxWeaponLevel(string maxEquipText)
        {
            switch (maxEquipText)
            {
                case "Med": return 4;
                case "Hvy": return 6;
                case "Vhvy": return 8;
                case "Aslt": return 10;
                case "Lght":
                default: return 2;
            }
        }

        private static void AppendHardpoints(StringBuilder sb, string prefix, int count)
        {
            for (int j = 1; j <= count; j++)
            {
                sb.Append(", ");
                sb.Append(prefix);
                sb.Append(j.ToString("D2"));
            }
        }

        protected void shipTypeSelector()
        {
            switch (shipTypeComboBox.Text)
            {
                case "FIGHTER":
                case "FREIGHTER":
                case "TRANSPORT":
                case "GUNBOAT":
                case "CRUISER":
                case "CAPITAL":
                    break;
                default:
                    shipTypeComboBox.Text = "FIGHTER";
                    break;
            }

            switch (shipTypeComboBox.Text)
            {
                case "FIGHTER":
                    SetShipLimits(0, 8, 0, 8, 0, 4, 0, 8, 20, 250, 5, 0, 2, 0, 4, 0, 2, 0, 2, 1000, 30000);
                    break;
                case "FREIGHTER":
                    SetShipLimits(3, 5, 3, 5, 0, 2, 0, 4, 750, 1000, 5, 1, 2, 0, 0, 0, 2, 0, 1, 1000, 30000);
                    break;
                case "TRANSPORT":
                    SetShipLimits(0, 0, 0, 12, 0, 0, 0, 0, 750000, 1000000, 500, 0, 2, 0, 0, 0, 2, 0, 0, 100000, 300000);
                    break;
                case "GUNBOAT":
                    SetShipLimits(0, 10, 0, 8, 0, 2, 0, 4, 7500, 10000, 50, 0, 2, 0, 2, 0, 2, 0, 0, 100000, 500000);
                    break;
                case "CRUISER":
                    SetShipLimits(0, 15, 0, 16, 0, 0, 0, 0, 75000, 100000, 500, 0, 3, 0, 0, 0, 0, 0, 0, 1000000, 3000000);
                    break;
                case "CAPITAL":
                    SetShipLimits(0, 20, 12, 22, 0, 6, 0, 6, 750000, 1000000, 500, 1, 6, 0, 6, 0, 2, 0, 6, 3000000, 9000000);
                    break;
            }

            switch ((int)shipClassNumericUpDown.Value)
            {
                case 0:
                    shieldTypeTextBox1.Text = "fighter";
                    shieldTypeTextBox2.Text = "fighter";
                    break;
                case 1:
                    shieldTypeTextBox1.Text = "elite";
                    shieldTypeTextBox2.Text = "fighter";
                    break;
                case 2:
                    shieldTypeTextBox1.Text = "freighter";
                    shieldTypeTextBox2.Text = "freighter";
                    break;
                case 3:
                    shieldTypeTextBox1.Text = "elite";
                    shieldTypeTextBox2.Text = "elite";
                    break;
            }

            CalculateManeuverability();
        }

        private void SetShipLimits(
            decimal gunMin, decimal gunMax,
            decimal turretMin, decimal turretMax,
            decimal torpMin, decimal torpMax,
            decimal missileMin, decimal missileMax,
            decimal cargoMin, decimal cargoMax, decimal cargoInc,
            decimal shieldMin, decimal shieldMax,
            decimal cdMin, decimal cdMax,
            decimal cmMin, decimal cmMax,
            decimal mineMin, decimal mineMax,
            decimal armorMin, decimal armorMax)
        {
            gunCountNumericUpDown.Minimum = gunMin;
            gunCountNumericUpDown.Maximum = gunMax;
            turretCountNumericUpDown.Minimum = turretMin;
            turretCountNumericUpDown.Maximum = turretMax;
            torpCountNumericUpDown.Minimum = torpMin;
            torpCountNumericUpDown.Maximum = torpMax;
            missileCountNumericUpDown.Minimum = missileMin;
            missileCountNumericUpDown.Maximum = missileMax;
            maxCargoNumericUpDown.Minimum = cargoMin;
            maxCargoNumericUpDown.Maximum = cargoMax;
            maxCargoNumericUpDown.Increment = cargoInc;
            maxShieldMountsNumericUpDown.Minimum = shieldMin;
            maxShieldMountsNumericUpDown.Maximum = shieldMax;
            maxDisruptorCountNumericUpDown.Minimum = cdMin;
            maxDisruptorCountNumericUpDown.Maximum = cdMax;
            counterMeasureCounterNumericUpDown.Minimum = cmMin;
            counterMeasureCounterNumericUpDown.Maximum = cmMax;
            mineCounterNumericUpDown.Minimum = mineMin;
            mineCounterNumericUpDown.Maximum = mineMax;
            maxArmorNumericUpDown.Minimum = armorMin;
            maxArmorNumericUpDown.Maximum = armorMax;
        }

        /// <summary>
        /// Generates FLMM XML string for a Freelancer ship entry.
        /// </summary>
        public string MakeFLMMString(string idsName,
                                     string shipModel,
                                     string shipDesc,
                                     string shipDetails,
                                     string gMount,
                                     string tMount,
                                     string missile,
                                     string torp,
                                     string armor,
                                     string maxCap,
                                     string maxBot,
                                     string cargo,
                                     string optEquip,
                                     string maxEquip,
                                     string auxComp,
                                     string mine,
                                     string counter,
                                     string disruptor)
        {
            StringBuilder sb = new StringBuilder();
            shipTypeSelector();
            CalculateManeuverability();

            string safeName = EscapeXmlText(idsName);
            string safeModel = EscapeXmlText(shipModel);
            string safeDesc = EscapeXmlText(shipDesc);
            string safeDetails = EscapeXmlText(shipDetails);
            string safeAux = EscapeXmlText(auxComp);

            sb.Append("<script>\n");
            sb.Append("<scriptversion>\n");
            sb.Append("1.4\n");
            sb.Append("</scriptversion>\n");
            sb.Append("<data file=\"data\\ships\\shiparch.ini\" method=\"append\">\n");
            sb.Append("<source>\n");
            sb.Append(";////////////////////////////////////////////////////ADDED BY XMLConverter\n");
            sb.Append(";/////////////////////////////////////////////////////////////By ArchKaine\n");
            sb.Append("[Ship]\n");
            sb.Append("ids_name = 0 ;GENERATESTRRES(\"" + idsName + "\")\n");
            sb.Append("ids_info = 0 ;GENERATEXMLRES(\"<xml><RDL><PUSH/><TEXT>\u00A0</TEXT><PARA/>");
            sb.Append("<TRA data=\"1\" mask=\"1\" def=\"-2\"/><JUST loc=\"center\"/><TEXT>Stats</TEXT><PARA/>");
            sb.Append("<TRA data=\"0\" mask=\"1\" def=\"-1\"/><JUST loc=\"left\"/><TEXT>\u00A0</TEXT><PARA/>");
            sb.Append("<TEXT>Gun/Turret Mounts: " + gMount + "/" + tMount + "</TEXT><PARA/>");
            sb.Append("<TEXT>Ordnance Mounts: " + missile + "/" + torp + "</TEXT><PARA/>");
            sb.Append("<TEXT>Armor: " + armor + "</TEXT><PARA/>");
            sb.Append("<TEXT>Max Capacitors/Nanobots: " + maxCap + "/" + maxBot + "</TEXT><PARA/>");
            sb.Append("<TEXT>Cargo Capacity: " + cargo + "</TEXT><PARA/>");
            sb.Append("<TEXT>Optimal/Max Equip. Lvl: " + optEquip + "/" + maxEquip + "</TEXT><PARA/>");
            sb.Append("<TEXT>Auxiliary Components: " + safeAux + "</TEXT><PARA/>");
            sb.Append("<TEXT>Additional Equipment: M(" + mine + "),CM(" + counter + "),CD(" + disruptor + ")</TEXT>");
            sb.Append("<PARA/><PARA/><POP/></RDL></xml>\")\n;//////////SPACER\n");

            sb.Append("ids_info1 = 0 ;GENERATEXMLRES(\"<xml><RDL><PUSH/>");
            sb.Append("<TRA data=\"1\" mask=\"1\" def=\"-2\"/><JUST loc=\"center\"/>");
            sb.Append("<TEXT>" + safeModel + " \"" + safeName + "\" " + safeDesc + "</TEXT><PARA/>");
            sb.Append("<TRA data=\"0\" mask=\"1\" def=\"-1\"/><JUST loc=\"left\"/><TEXT>\u00A0</TEXT><PARA/>");
            sb.Append("<TEXT>" + safeDetails + "</TEXT><PARA/>");
            sb.Append("<POP/></RDL></xml>\")\n;//////////SPACER\n");

            sb.Append("ids_info2 = 0 ;GENERATEXMLRES(\"<xml><RDL><PUSH/><TEXT>\u00A0</TEXT><PARA/>");
            sb.Append("<TEXT>Gun/Turret Mounts: </TEXT><PARA/>");
            sb.Append("<TEXT>Ordnance Mounts: </TEXT><PARA/>");
            sb.Append("<TEXT>Armor: </TEXT><PARA/>");
            sb.Append("<TEXT>Max Capacitors/Nanobots: </TEXT><PARA/>");
            sb.Append("<TEXT>Cargo Capacity: </TEXT><PARA/>");
            sb.Append("<TEXT>Optimal/Max Equip. Lvl: </TEXT><PARA/>");
            sb.Append("<TEXT>Auxiliary Components: </TEXT><PARA/>");
            sb.Append("<TEXT>Additional Equipment: </TEXT>");
            sb.Append("<POP/></RDL></xml>\")\n;//////////SPACER\n");

            sb.Append("ids_info3 = 0 ;GENERATEXMLRES(\"<xml><RDL><PUSH/><TEXT>\u00A0</TEXT><PARA/>");
            sb.Append("<TEXT>" + gMount + "/" + tMount + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + missile + "/" + torp + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + armor + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + maxCap + "/" + maxBot + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + cargo + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + optEquip + "/" + maxEquip + "</TEXT><PARA/>");
            sb.Append("<TEXT>" + safeAux + "</TEXT><PARA/>");
            sb.Append("<TEXT>M(" + mine + "),CM(" + counter + "),CD(" + disruptor + ")</TEXT>");
            sb.Append("<POP/></RDL></xml>\")\n;//////////SPACER\n");

            sb.Append("ship_class = " + shipClassNumericUpDown.Text + "\n");
            sb.Append("nickname = " + shipArchNickNameTextBox.Text.Trim() + "\n");
            sb.Append("msg_id_prefix = " + messageIDComboBox.Text.Trim() + "\n");
            sb.Append("mission_property = can_use_berths\n");
            sb.Append("LODranges = 0, 25000\n");
            sb.Append("type = " + shipTypeComboBox.Text + "\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";/////////////////////////////////CMP, MAT, and cockpit info\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");

            string cmpPath = NormalizeFreelancerDataPath(cmpFilePathTextBox.Text);
            if (!string.IsNullOrEmpty(cmpPath))
            {
                sb.Append("DA_archetype = " + cmpPath + "\n");
            }

            string matPath = NormalizeFreelancerDataPath(matFilePathTextBox.Text);
            if (!string.IsNullOrEmpty(matPath))
            {
                sb.Append("material_library = " + matPath + "\n");
            }

            sb.Append("material_library = fx\\envmapbasic.mat\n");
            sb.Append("envmap_material = envmapbasic\n");

            string cockpitPath = NormalizeFreelancerDataPath(cockpitIniFilePathTextBox.Text);
            if (!string.IsNullOrEmpty(cockpitPath))
            {
                sb.Append("cockpit = " + cockpitPath + "\n");
            }

            sb.Append("pilot_mesh = " + pilotMeshComboBox.Text.Trim() + "\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";///////////////////////////////////////////Bots, Bats, Info\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("nanobot_limit = " + maxNanobotTextBox.Text.Trim() + "\n");
            sb.Append("shield_battery_limit = " + maxCapacitorTextBox.Text.Trim() + "\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";////////////////////////////////////Ship Mass and Hold Size\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("mass = " + shipMassNumericUpDown.Value + "\n");
            sb.Append("hold_size = " + maxCargoNumericUpDown.Value + "\n");
            sb.Append("linear_drag = 1.000000\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("fuse = intermed_damage_smallship01, 0.000000, 400\n");
            sb.Append("fuse = intermed_damage_smallship02, 0.000000, 200\n");
            sb.Append("fuse = intermed_damage_smallship03, 0.000000, 133\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";/////////////////////////////////////////////Max Bank Angle\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("max_bank_angle = " + maxBankAngleNumericUpDown.Text + "\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("camera_offset = 13, 47\n");
            sb.Append("camera_angular_acceleration = 0.050000\n");
            sb.Append("camera_horizontal_turn_angle = 17\n");
            sb.Append("camera_vertical_turn_up_angle = 5\n");
            sb.Append("camera_vertical_turn_down_angle = 25\n");
            sb.Append("camera_turn_look_ahead_slerp_amount = 1.000000\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";////////////////////////////////////////Hits and Expl. Info\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("hit_pts = " + maxArmorNumericUpDown.Value + "\n");
            sb.Append("explosion_arch = explosion_li_freighter\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("surface_hit_effects = 0, small_hull_hit_light01, small_hull_hit_light02, small_hull_hit_light03\n");
            sb.Append("surface_hit_effects = 150, small_hull_hit_medium01, small_hull_hit_medium02, small_hull_hit_medium03\n");
            sb.Append("surface_hit_effects = 300, small_hull_hit_heavy01, small_hull_hit_heavy02, small_hull_hit_heavy03\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append(";//////////////////////////////////////////Maneuvering Stats\n");
            sb.Append(";////////////////////////Determined by a spreadsheet by Arch\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("steering_torque = " + torqueNumericUpDown.Text + "," + torqueNumericUpDown.Text + "," + torqueNumericUpDown.Text + "\n");
            sb.Append("angular_drag = " + dragNumericUpDown.Text + "," + dragNumericUpDown.Text + "," + dragNumericUpDown.Text + "\n");
            sb.Append("rotation_inertia = " + inertiaNumericUpDown.Text + "," + inertiaNumericUpDown.Text + "," + inertiaNumericUpDown.Text + "\n");
            sb.Append(";///////////////////////////////////////////////////////////\n");
            sb.Append("nudge_force = 90000\n");
            sb.Append("strafe_force = 94000\n");
            sb.Append("strafe_power_usage = 2\n");
            sb.Append("bay_door_anim = Sc_open baydoor\n");
            sb.Append("bay_doors_open_snd = cargo_doors_open\n");
            sb.Append("bay_doors_close_snd = cargo_doors_close\n");
            sb.Append("HP_bay_surface = HpBayDoor01\n");
            sb.Append("HP_bay_external = HpBayDoor02\n");
            sb.Append("HP_tractor_source = HpTractor_Source\n");
            sb.Append("num_exhaust_nozzles = " + engineCountNumericUpDown.Value + "\n");

            int shieldMounts = (int)maxShieldMountsNumericUpDown.Value;
            int specialMounts = (int)maxSpecialMountsNumericUpDown.Value;
            int shieldLevel = (int)maxShieldLevelNumericUpDown.Value;
            int gunCount = (int)gunCountNumericUpDown.Value;
            int turretCount = (int)turretCountNumericUpDown.Value;
            int torpCount = (int)torpCountNumericUpDown.Value;
            int thrusterCount = (int)thrusterCountNumericUpDown.Value;
            int mineCount = (int)mineCounterNumericUpDown.Value;
            int cmCount = (int)counterMeasureCounterNumericUpDown.Value;

            string sType1 = shieldTypeTextBox1.Text;
            string sType2 = shieldTypeTextBox2.Text;

            sb.Append("shield_link = l_" + sType1 + "_shield01, HpMount");
            AppendHardpoints(sb, "HpShield", shieldMounts);
            AppendHardpoints(sb, "HpSpecial", specialMounts);
            if (canMountPowerGenCheckBox.Checked)
            {
                sb.Append(", SpConnect01");
            }
            sb.Append("\n");

            sb.Append("hp_type = hp_" + sType2 + "_shield_generator, HpCloak");
            AppendHardpoints(sb, "HpSpecial", specialMounts);
            sb.Append("\n");

            if (shieldMounts > 0)
            {
                for (int i = shieldLevel; i > 0; i--)
                {
                    sb.Append("hp_type = hp_" + sType1 + "_shield_special_" + i);
                    AppendHardpoints(sb, "HpShield", shieldMounts);
                    sb.Append("\n");
                }
            }

            if (adminShipCheckBox.Checked && shieldMounts > 0)
            {
                sb.Append("hp_type = hp_freighter_shield_special_3");
                AppendHardpoints(sb, "HpShield", shieldMounts);
                sb.Append("\n");
            }

            if (canMountPowerGenCheckBox.Checked)
            {
                sb.Append("hp_type = hp_fighter_shield_special_2, SpConnect01\n");
            }

            int maxWeaponLevel = GetMaxWeaponLevel(maxEquipComboBox.Text);

            if (gunCount > 0)
            {
                for (int i = maxWeaponLevel; i > 0; i--)
                {
                    sb.Append("hp_type = hp_gun_special_" + i);
                    AppendHardpoints(sb, "HpWeapon", gunCount);
                    sb.Append("\n");
                }
            }

            if (turretCount > 0)
            {
                for (int i = maxWeaponLevel; i > 0; i--)
                {
                    sb.Append("hp_type = hp_turret_special_" + i);
                    AppendHardpoints(sb, "HpTurret", turretCount);
                    sb.Append("\n");
                }
            }

            if (torpCount > 0)
            {
                for (int i = 2; i > 0; i--)
                {
                    sb.Append("hp_type = hp_torpedo_special_" + i);
                    AppendHardpoints(sb, "HpTorpedo", torpCount);
                    sb.Append("\n");
                }
            }

            if (thrusterCount > 0)
            {
                sb.Append("hp_type = hp_thruster");
                AppendHardpoints(sb, "HpThruster", thrusterCount);
                sb.Append("\n");
            }

            if (mineCount > 0)
            {
                sb.Append("hp_type = hp_mine_dropper");
                AppendHardpoints(sb, "HpMine", mineCount);
                sb.Append("\n");
            }

            if (cmCount > 0)
            {
                sb.Append("hp_type = hp_countermeasure_dropper");
                AppendHardpoints(sb, "HpCM", cmCount);
                sb.Append("\n");
            }

            sb.Append("</source>\n");
            sb.Append("</data>\n");
            sb.Append("</script>\n");
            return sb.ToString();
        }

        protected bool CalculateManeuverability()
        {
            decimal guns = gunCountNumericUpDown.Value;
            decimal turrets = turretCountNumericUpDown.Value;
            decimal missiles = missileCountNumericUpDown.Value;
            decimal torps = torpCountNumericUpDown.Value;
            decimal mines = mineCounterNumericUpDown.Value;
            decimal cm = counterMeasureCounterNumericUpDown.Value;
            decimal cargo = maxCargoNumericUpDown.Value;
            decimal shields = maxShieldMountsNumericUpDown.Value;
            decimal hits = maxArmorNumericUpDown.Value;

            decimal power = (guns + turrets + missiles + torps + mines + cm) * 4m;
            decimal mass = (guns * 4m) + (turrets * 4m) + (torps * 8m) + (power / 25m) + (hits / 250m) + cargo + (shields * 75m);

            if (spaceSuperiorityCheckBox.Checked)
            {
                mass /= 2m;
            }

            mass = Math.Clamp(mass, shipMassNumericUpDown.Minimum, shipMassNumericUpDown.Maximum);
            shipMassNumericUpDown.Value = mass;

            const decimal baseTorque = 2000000m;
            const decimal baseDrag = 1000000m;
            const decimal baseInertia = 100000m;

            decimal steeringTorque;
            decimal angularDrag;
            decimal rotationInertia;

            switch (shipTypeComboBox.Text)
            {
                case "FREIGHTER":
                    steeringTorque = baseTorque - (mass * 650m);
                    angularDrag = baseDrag;
                    rotationInertia = baseInertia;
                    break;
                case "TRANSPORT":
                    steeringTorque = (baseTorque * 1000m) - (mass * 700m);
                    angularDrag = baseDrag * 1000m;
                    rotationInertia = baseInertia * 1000m;
                    break;
                case "GUNBOAT":
                    steeringTorque = (baseTorque * 100m) - (mass * 5850m);
                    angularDrag = baseDrag * 100m;
                    rotationInertia = baseInertia * 100m;
                    break;
                case "CRUISER":
                    steeringTorque = (baseTorque * 100m) - (mass * 750m);
                    angularDrag = baseDrag * 100m;
                    rotationInertia = baseInertia * 100m;
                    break;
                case "CAPITAL":
                    steeringTorque = (baseTorque * 1000m) - (mass * 750m);
                    angularDrag = baseDrag * 1000m;
                    rotationInertia = baseInertia * 1000m;
                    break;
                case "FIGHTER":
                default:
                    steeringTorque = baseTorque - (mass * 500m);
                    angularDrag = baseDrag;
                    rotationInertia = baseInertia;
                    break;
            }

            torqueNumericUpDown.Text = steeringTorque.ToString();
            dragNumericUpDown.Text = angularDrag.ToString();
            inertiaNumericUpDown.Text = rotationInertia.ToString();

            return true;
        }

        private void UpdateShipSelectionButton_Click(object sender, EventArgs e)
        {
            shipTypeSelector();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            searchableRichTextBox1.Text = MakeFLMMString(
                shipNameTextBox.Text,
                shipModelTextBox.Text,
                shipRoleTextBox.Text,
                shipDetailsTextBox.Text,
                gunCountNumericUpDown.Text,
                turretCountNumericUpDown.Text,
                missileCountNumericUpDown.Text,
                torpCountNumericUpDown.Text,
                maxArmorNumericUpDown.Text,
                maxCapacitorTextBox.Text,
                maxNanobotTextBox.Text,
                maxCargoNumericUpDown.Text,
                optEquipComboBox.Text,
                maxEquipComboBox.Text,
                auxComponentsTextBox.Text,
                mineCounterNumericUpDown.Text,
                counterMeasureCounterNumericUpDown.Text,
                maxDisruptorCountNumericUpDown.Text);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                cmpFilePathTextBox.Text = openFileDialog1.FileName;
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                matFilePathTextBox.Text = openFileDialog1.FileName;
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                cockpitIniFilePathTextBox.Text = openFileDialog1.FileName;
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                pilotMeshComboBox.Text = openFileDialog1.FileName;
            }
        }
    }
}
