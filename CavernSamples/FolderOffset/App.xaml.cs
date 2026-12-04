using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace FolderOffset {
    /// <summary>
    /// Application entry point.
    /// </summary>
    public partial class App : Application {
        /// <summary>
        /// Load base string resources and the culture-specific override before the startup window is created.
        /// </summary>
        public App() {
            string directory = Path.Combine(AppContext.BaseDirectory, "Resources");
            string baseFile = Path.Combine(directory, "FolderOffsetStrings.xaml");
            string localizedFile = Path.Combine(directory, $"FolderOffsetStrings.{CultureInfo.CurrentUICulture.Name}.xaml");

            ResourceDictionary strings = new();
            strings.MergedDictionaries.Add(LoadDictionary(baseFile));
            if (File.Exists(localizedFile)) {
                strings.MergedDictionaries.Add(LoadDictionary(localizedFile));
            }
            Resources.MergedDictionaries.Add(strings);
        }

        /// <summary>
        /// Load a loose resource dictionary XAML file.
        /// </summary>
        static ResourceDictionary LoadDictionary(string path) {
            using FileStream stream = File.OpenRead(path);
            return (ResourceDictionary)XamlReader.Load(stream);
        }
    }
}
