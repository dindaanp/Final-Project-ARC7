// LETAKKAN DI FOLDER:  Assets/Editor/BastionSetupTool.cs
// (folder harus bernama persis "Editor". Buat dulu jika belum ada.)
//
// Alat sekali pakai untuk mengubah robot Medic menjadi BASTION:
//  - melepas komponen MedicAI
//  - menambah RobotFSM dan mengisinya
//  - membuat aset BastionWeights
//  - membuat FirePoint
//  - menyalin Projectile Prefab dan layer Perception dari robot penembak lain (LANCE)
//
// Menu: RobotArena > Setup BASTION dari Medic

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RobotArena;
using RobotArena.Enemy;
using RobotArena.DebugTools;

namespace RobotArena.EditorTools
{
    public class BastionSetupTool : EditorWindow
    {
        private GameObject medicObject;
        private GameObject referenceShooter;
        private bool renameToBastion = true;
        private Vector3 firePointOffset = new Vector3(0f, 1.2f, 0.6f);

        [MenuItem("RobotArena/Setup BASTION dari Medic")]
        private static void Open()
        {
            GetWindow<BastionSetupTool>("Setup BASTION");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "1) Seret robot MEDIC dari Hierarchy (scene RobotArena) ke kotak pertama.\n" +
                "2) Seret robot LANCE (sniper) ke kotak kedua. Dipakai untuk menyalin Projectile Prefab dan layer Perception.\n" +
                "3) Klik Setup BASTION.",
                MessageType.Info);

            medicObject = (GameObject)EditorGUILayout.ObjectField("Robot Medic (di scene)", medicObject, typeof(GameObject), true);
            referenceShooter = (GameObject)EditorGUILayout.ObjectField("Robot penembak acuan (LANCE)", referenceShooter, typeof(GameObject), true);
            renameToBastion = EditorGUILayout.Toggle("Ganti nama jadi BASTION", renameToBastion);
            firePointOffset = EditorGUILayout.Vector3Field("Posisi FirePoint (lokal)", firePointOffset);

            GUI.enabled = medicObject != null;
            if (GUILayout.Button("Setup BASTION")) Setup();
            GUI.enabled = true;
        }

        private void Setup()
        {
            // 1. Lepas MedicAI. Dicari lewat NAMA supaya alat ini tetap jalan walau MedicAI.cs sudah dihapus.
            bool hasMissing = false;
            foreach (Component c in medicObject.GetComponents<Component>())
            {
                if (c == null) { hasMissing = true; continue; }
                if (c.GetType().Name == "MedicAI") Undo.DestroyObjectImmediate(c);
            }
            if (hasMissing) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(medicObject);

            // 2. Aset bobot BASTION
            RobotUtilityWeights weights = GetOrCreateWeights();

            // 3. RobotFSM
            RobotFSM fsm = medicObject.GetComponent<RobotFSM>();
            if (fsm == null) fsm = Undo.AddComponent<RobotFSM>(medicObject);

            // 4. FirePoint
            Transform firePoint = medicObject.transform.Find("FirePoint");
            if (firePoint == null)
            {
                GameObject fp = new GameObject("FirePoint");
                Undo.RegisterCreatedObjectUndo(fp, "Buat FirePoint");
                fp.transform.SetParent(medicObject.transform, false);
                fp.transform.localPosition = firePointOffset;
                fp.transform.localRotation = Quaternion.identity;
                firePoint = fp.transform;
            }

            // 5. Isi field RobotFSM
            SerializedObject so = new SerializedObject(fsm);
            SetObject(so, "utilityWeights", weights);
            SetObject(so, "firePoint", firePoint);
            SetFloat(so, "weaponCooldown", 1.5f);
            SetInt(so, "damage", 8);
            SetFloat(so, "alertDelay", 0.5f);
            SetBool(so, "strafeWhenHard", true);
            SetBool(so, "stationarySniper", false);

            bool projectileCopied = false;
            if (referenceShooter != null)
            {
                RobotFSM refFsm = referenceShooter.GetComponent<RobotFSM>();
                if (refFsm != null)
                {
                    SerializedObject refSo = new SerializedObject(refFsm);
                    SerializedProperty refProjectile = refSo.FindProperty("projectilePrefab");
                    if (refProjectile != null && refProjectile.objectReferenceValue != null)
                    {
                        SetObject(so, "projectilePrefab", refProjectile.objectReferenceValue);
                        projectileCopied = true;
                    }
                }
            }
            so.ApplyModifiedProperties();

            // 6. Salin layer Perception dari robot acuan
            bool layersCopied = false;
            RobotPerception myPerception = medicObject.GetComponent<RobotPerception>();
            if (referenceShooter != null && myPerception != null)
            {
                RobotPerception refPerception = referenceShooter.GetComponent<RobotPerception>();
                if (refPerception != null)
                {
                    SerializedObject mine = new SerializedObject(myPerception);
                    SerializedObject theirs = new SerializedObject(refPerception);
                    SerializedProperty myPlayer = mine.FindProperty("playerLayer");
                    SerializedProperty myObstacle = mine.FindProperty("obstacleLayer");
                    SerializedProperty refPlayer = theirs.FindProperty("playerLayer");
                    SerializedProperty refObstacle = theirs.FindProperty("obstacleLayer");
                    if (myPlayer != null && myObstacle != null && refPlayer != null && refObstacle != null)
                    {
                        myPlayer.intValue = refPlayer.intValue;
                        myObstacle.intValue = refObstacle.intValue;
                        mine.ApplyModifiedProperties();
                        layersCopied = true;
                    }
                }
            }

            // 7. Team = Enemy
            HealthSystem health = medicObject.GetComponent<HealthSystem>();
            if (health != null)
            {
                SerializedObject hso = new SerializedObject(health);
                SerializedProperty team = hso.FindProperty("team");
                if (team != null)
                {
                    team.enumValueIndex = (int)Team.Enemy;
                    hso.ApplyModifiedProperties();
                }
            }

            // 8. Label debug F1
            if (medicObject.GetComponent<RobotDebugDisplay>() == null)
                Undo.AddComponent<RobotDebugDisplay>(medicObject);

            if (renameToBastion)
            {
                Undo.RecordObject(medicObject, "Ganti nama BASTION");
                medicObject.name = "BASTION";
            }

            if (medicObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(medicObject.scene);
            Selection.activeGameObject = medicObject;
            EditorGUIUtility.PingObject(medicObject);

            string report =
                "BASTION siap.\n" +
                "- MedicAI dilepas, RobotFSM dipasang, BastionWeights dibuat.\n" +
                "- FirePoint: " + (firePoint != null ? "ada" : "TIDAK ADA") + " (cek posisinya, sumbu biru harus menghadap depan).\n" +
                "- Projectile Prefab: " + (projectileCopied ? "disalin dari robot acuan" : "BELUM TERISI, isi manual di RobotFSM") + ".\n" +
                "- Layer Perception: " + (layersCopied ? "disalin dari robot acuan" : "BELUM DISALIN, isi manual di RobotPerception") + ".\n" +
                "Jika Medic adalah instance prefab: Inspector > Overrides > Apply All.";

            Debug.Log(report);
            EditorUtility.DisplayDialog("Setup BASTION", report, "OK");
        }

        private static RobotUtilityWeights GetOrCreateWeights()
        {
            string folder = AssetDatabase.IsValidFolder("Assets/NPC") ? "Assets/NPC" : "Assets";
            string path = folder + "/BastionWeights.asset";

            RobotUtilityWeights w = AssetDatabase.LoadAssetAtPath<RobotUtilityWeights>(path);
            if (w == null)
            {
                w = ScriptableObject.CreateInstance<RobotUtilityWeights>();
                AssetDatabase.CreateAsset(w, path);
            }

            // Cover Weight HARUS lebih kecil dari Attack Weight agar BASTION tidak
            // bersembunyi terus di difficulty rendah.
            w.attackWeight = 1.0f;
            w.maintainDistanceWeight = 1.0f;
            w.coverWeight = 0.9f;
            w.retreatWeight = 1.2f;
            w.idealCombatDistance = 8f;
            w.attackRange = 10f;
            w.retreatHPThreshold = 0.35f;
            w.hideAfterShooting = true;
            w.isMelee = false;
            w.keepMovingWhileAttacking = false;   // diatur DDA lewat strafeWhenHard
            w.strafeDistance = 3f;

            EditorUtility.SetDirty(w);
            AssetDatabase.SaveAssets();
            return w;
        }

        private static void SetObject(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("Field tidak ditemukan: " + field); return; }
            p.objectReferenceValue = value;
        }

        private static void SetFloat(SerializedObject so, string field, float value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("Field tidak ditemukan: " + field); return; }
            p.floatValue = value;
        }

        private static void SetInt(SerializedObject so, string field, int value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("Field tidak ditemukan: " + field); return; }
            p.intValue = value;
        }

        private static void SetBool(SerializedObject so, string field, bool value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("Field tidak ditemukan: " + field); return; }
            p.boolValue = value;
        }
    }
}