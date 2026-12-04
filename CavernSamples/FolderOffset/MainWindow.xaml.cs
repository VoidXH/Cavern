using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;

using Cavern.QuickEQ.Equalization;

namespace FolderOffset {
    /// <summary>
    /// Offsets all Equalizer curves in a folder by a whole-number dB amount and overwrites them.
    /// </summary>
    public partial class MainWindow : Window {
        /// <summary>
        /// Resolve a localized string from the application resources.
        /// </summary>
        static readonly Func<string, string> GetString = key =>
            (string)Application.Current.Resources[key];

        /// <summary>
        /// Calibration files found in the selected folder.
        /// </summary>
        readonly List<string> calibrationFiles = new();

        /// <summary>
        /// Current offset value in dB.
        /// </summary>
        double offset;

        /// <summary>
        /// Interaction logic for MainWindow.
        /// </summary>
        public MainWindow() {
            InitializeComponent();
            offsetSlider.Label = GetString("FoOL");
        }

        /// <summary>
        /// Open a folder picker and load calibration files from it.
        /// </summary>
        void BrowseClick(object sender, RoutedEventArgs e) {
            Microsoft.Win32.OpenFolderDialog dialog = new();
            if (dialog.ShowDialog() == true) {
                SelectFolder(dialog.FolderName);
            }
        }

        /// <summary>
        /// Set the selected folder and enumerate calibration files.
        /// </summary>
        void SelectFolder(string path) {
            folderPath.Text = path;
            calibrationFiles.Clear();
            calibrationFiles.AddRange(Directory.GetFiles(path, "*.txt", SearchOption.TopDirectoryOnly));
            fileCount.Text = string.Format(GetString("FoFC"), calibrationFiles.Count);
        }

        /// <summary>
        /// Update the offset text when the slider changes.
        /// </summary>
        void OffsetChanged(object sender, RoutedPropertyChangedEventArgs<double> e) {
            offset = Math.Round(offsetSlider.Value);
            offsetSlider.Value = offset;
        }

        /// <summary>
        /// Apply the offset to all calibration files and overwrite them.
        /// </summary>
        void ProcessClick(object sender, RoutedEventArgs e) {
            if (calibrationFiles.Count == 0) {
                MessageBox.Show(GetString("FoNF"), GetString("FoTi"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int processed = 0;
            foreach (string file in calibrationFiles) {
                try {
                    Equalizer equalizer = EQGenerator.FromCalibrationFile(file);
                    equalizer.ExportToDirac(file, offset);
                    processed++;
                } catch (Exception ex) {
                    MessageBox.Show(string.Format(GetString("FoFa"), Path.GetFileName(file), ex.Message),
                        GetString("FoTi"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            MessageBox.Show(string.Format(GetString("FoDo"), processed, calibrationFiles.Count),
                GetString("FoTi"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
