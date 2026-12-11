using System.IO;
using UnityEditor;
using UnityEngine;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using PilloRhythm.Core;

namespace PilloRhythm.Editor
{
    [CustomEditor(typeof(MidiLevelDataAsset))]
    public class MidiLevelDataEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            // Show the default asset fields.
            DrawDefaultInspector();

            MidiLevelDataAsset levelData = (MidiLevelDataAsset)target;

            DrawPlayerAudioImportWarning(levelData);

            GUILayout.Space(10);
            // Add a button to import MIDI notes.
            if (GUILayout.Button("Import Notes from MIDI (9 Channels + Auto Tempo Map)", GUILayout.Height(34)))
            {
                ImportMidi(levelData);
            }
        }

        private void DrawPlayerAudioImportWarning(MidiLevelDataAsset levelData)
        {
            // Stop if no player audio is assigned.
            if (levelData.playerClip == null) return;

            string clipPath = AssetDatabase.GetAssetPath(levelData.playerClip);
            AudioImporter importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
            if (importer == null) return;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // Check if the audio uses the best settings for playback.
            bool isOptimal = settings.loadType == AudioClipLoadType.DecompressOnLoad
                          && settings.compressionFormat == AudioCompressionFormat.PCM;

            if (!isOptimal)
            {
                // Show a warning and offer to fix the settings.
                GUILayout.Space(8);
                EditorGUILayout.HelpBox(
                    "player.wav is not set to 'Decompress On Load' + 'PCM'. Compressed formats (e.g., Vorbis) cause inaccurate slicing and seek lag.",
                    MessageType.Warning);

                if (GUILayout.Button("Fix player.wav Import Settings (PCM + Decompress On Load)"))
                {
                    // Apply settings that improve audio timing.
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                    Debug.Log($"[MidiLevelDataEditor] Updated '{levelData.playerClip.name}' to PCM + Decompress On Load.");
                }
            }
        }

        private void ImportMidi(MidiLevelDataAsset levelData)
        {
            // Stop if no MIDI file is assigned.
            if (levelData.midiFileAsset == null)
            {
                Debug.LogWarning("[MidiLevelDataEditor] Assign a .mid file to 'Midi File Asset' first.");
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(levelData.midiFileAsset);
            string fullPath = Path.GetFullPath(assetPath);

            // Check that the MIDI file exists.
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[MidiLevelDataEditor] MIDI file not found at: {fullPath}");
                return;
            }

            MidiFile midiFile = MidiFile.Read(fullPath);
            TempoMap tempoMap = midiFile.GetTempoMap();

            Undo.RecordObject(levelData, "Import MIDI Notes (9 Channels)");
            // Remove notes from a previous import.
            levelData.notes.Clear();

            foreach (var midiNote in midiFile.GetNotes())
            {
                // Convert MIDI note times to seconds.
                MetricTimeSpan startMetric = midiNote.TimeAs<MetricTimeSpan>(tempoMap);
                MetricTimeSpan lengthMetric = midiNote.LengthAs<MetricTimeSpan>(tempoMap);

                double startSec = startMetric.TotalMicroseconds / 1_000_000.0;
                double audioDurSec = lengthMetric.TotalMicroseconds / 1_000_000.0;

                PilloNoteType mappedType = MapChannelToPilloType(midiNote.Channel);
                (int minP, int maxP) = GetDefaultPressureRange(mappedType);

                bool isTap = mappedType == PilloNoteType.NormalTap
                          || mappedType == PilloNoteType.SoftTap
                          || mappedType == PilloNoteType.HardTap;

                // Add the converted note to the level data.
                levelData.notes.Add(new NoteEventData
                {
                    hitTimeSeconds = startSec,
                    audioDurationSeconds = audioDurSec,
                    playableDurationSeconds = (isTap || mappedType == PilloNoteType.AutoPlay) ? 0.0 : audioDurSec,
                    noteType = mappedType,
                    minPressure = minP,
                    maxPressure = maxP
                });
            }

            // Sort notes by their hit time and save the asset.
            levelData.notes.Sort((a, b) => a.hitTimeSeconds.CompareTo(b.hitTimeSeconds));
            EditorUtility.SetDirty(levelData);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MidiLevelDataEditor] Imported {levelData.notes.Count} notes using 9-Channel mapping + Tempo Map from '{levelData.midiFileAsset.name}'.");
        }

        private static PilloNoteType MapChannelToPilloType(int midiChannel)
        {
            // Convert each MIDI channel to a Pillo note type.
            return midiChannel switch
            {
                0 => PilloNoteType.AutoPlay,       // Channel 0 (Color 1)
                1 => PilloNoteType.NormalTap,      // Channel 1 (Color 2)
                2 => PilloNoteType.NormalHold,     // Channel 2 (Color 3)
                3 => PilloNoteType.SoftTap,        // Channel 3 (Color 4)
                4 => PilloNoteType.HardTap,        // Channel 4 (Color 5)
                5 => PilloNoteType.SoftHold,       // Channel 5 (Color 6)
                6 => PilloNoteType.HardHold,       // Channel 6 (Color 7)
                7 => PilloNoteType.GradualPress,   // Channel 7 (Color 8)
                8 => PilloNoteType.GradualRelease, // Channel 8 (Color 9)
                _ => PilloNoteType.NormalTap
            };
        }

        private static (int min, int max) GetDefaultPressureRange(PilloNoteType type)
        {
            // Get the default pressure range for the note type.
            return type switch
            {
                PilloNoteType.AutoPlay => (0, 0),
                PilloNoteType.NormalTap => (15, 100),
                PilloNoteType.NormalHold => (15, 100),
                PilloNoteType.SoftTap => (15, 55),
                PilloNoteType.HardTap => (55, 100),
                PilloNoteType.SoftHold => (15, 55),
                PilloNoteType.HardHold => (55, 100),
                PilloNoteType.GradualPress => (15, 100),
                PilloNoteType.GradualRelease => (15, 100),
                _ => (15, 100)
            };
        }
    }
}