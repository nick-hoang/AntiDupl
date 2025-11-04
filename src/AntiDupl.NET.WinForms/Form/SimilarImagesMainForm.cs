/*
* AntiDupl.NET Program (http://ermig1979.github.io/AntiDupl).
*
* Copyright (c) 2002-2023 Yermalayeu Ihar.
*
* Permission is hereby granted, free of charge, to any person obtaining a copy 
* of this software and associated documentation files (the "Software"), to deal
* in the Software without restriction, including without limitation the rights
* to use, copy, modify, merge, publish, distribute, sublicense, and/or sell 
* copies of the Software, and to permit persons to whom the Software is 
* furnished to do so, subject to the following conditions:
*
* The above copyright notice and this permission notice shall be included in 
* all copies or substantial portions of the Software.
*
* THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR 
* IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, 
* FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE 
* AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER 
* LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
* OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE 
* SOFTWARE.
*/
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using AntiDupl.NET.Core;
using AntiDupl.NET.Core.Original;

namespace AntiDupl.NET.WinForms
{
    public partial class SimilarImagesMainForm : System.Windows.Forms.Form
    {
        private const int MIN_HEIGHT = 600;
        private const int MIN_WIDTH = 1000;

        private CoreLib m_core;
        private Options m_options;
        private CoreOptions m_coreOptions;
        private CoreImageInfo m_currentImageInfo;

        private Button m_selectFileButton;
        private Button m_searchButton;
        private PictureBox m_previewPictureBox;
        private DataGridView m_resultsGridView;
        private Label m_fileNameLabel;
        private StatusStrip m_statusStrip;
        private ToolStripStatusLabel m_statusLabel;
        private SplitContainer m_splitContainer;
        private MainMenu m_mainMenu;

        public SimilarImagesMainForm()
        {
            m_core = new CoreLib(Resources.UserPath);
            m_options = Options.Load();
            if (m_options.loadProfileOnLoading)
                m_coreOptions = CoreOptions.Load(m_options.coreOptionsFileName, m_core, m_options.onePath);
            else
            {
                m_options.coreOptionsFileName = Options.GetDefaultCoreOptionsFileName();
                m_coreOptions = new CoreOptions(m_core);
            }
            Resources.Strings.SetCurrent(m_options.Language);

            InitializeComponents();
            UpdateStatus("Ready. Select an image file to search for similar images.");
        }

        private void InitializeComponents()
        {
            Text = Application.ProductName + " - Similar Images Search";
            Size = new Size(MIN_WIDTH, MIN_HEIGHT);
            MinimumSize = new Size(MIN_WIDTH, MIN_HEIGHT);
            Icon = Resources.Icons.Get(Icon.Size);
            StartPosition = FormStartPosition.CenterScreen;

            // Top panel with file picker and search button
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 60;
            topPanel.Padding = new Padding(10);

            m_selectFileButton = new Button();
            m_selectFileButton.Text = "Select Image File...";
            m_selectFileButton.Size = new Size(150, 30);
            m_selectFileButton.Location = new Point(10, 15);
            m_selectFileButton.Click += new EventHandler(OnSelectFileClick);

            m_searchButton = new Button();
            m_searchButton.Text = "Search Similar Images";
            m_searchButton.Size = new Size(150, 30);
            m_searchButton.Location = new Point(170, 15);
            m_searchButton.Enabled = false;
            m_searchButton.Click += new EventHandler(OnSearchClick);

            m_fileNameLabel = new Label();
            m_fileNameLabel.AutoSize = true;
            m_fileNameLabel.Location = new Point(330, 20);
            m_fileNameLabel.Text = "No file selected";

            topPanel.Controls.Add(m_selectFileButton);
            topPanel.Controls.Add(m_searchButton);
            topPanel.Controls.Add(m_fileNameLabel);

            // Split container for preview and results
            m_splitContainer = new SplitContainer();
            m_splitContainer.Dock = DockStyle.Fill;
            m_splitContainer.Orientation = Orientation.Horizontal;
            m_splitContainer.SplitterDistance = 300;
            m_splitContainer.FixedPanel = FixedPanel.None;

            // Preview panel
            Panel previewPanel = new Panel();
            previewPanel.Dock = DockStyle.Fill;
            previewPanel.BorderStyle = BorderStyle.FixedSingle;
            previewPanel.Padding = new Padding(10);

            Label previewLabel = new Label();
            previewLabel.Text = "Image Preview:";
            previewLabel.AutoSize = true;
            previewLabel.Location = new Point(10, 10);

            m_previewPictureBox = new PictureBox();
            m_previewPictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            m_previewPictureBox.Dock = DockStyle.Fill;
            m_previewPictureBox.BorderStyle = BorderStyle.Fixed3D;
            m_previewPictureBox.BackColor = Color.LightGray;

            previewPanel.Controls.Add(previewLabel);
            previewPanel.Controls.Add(m_previewPictureBox);
            previewLabel.BringToFront();

            // Results grid view
            m_resultsGridView = new DataGridView();
            m_resultsGridView.Dock = DockStyle.Fill;
            m_resultsGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            m_resultsGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            m_resultsGridView.MultiSelect = false;
            m_resultsGridView.ReadOnly = true;
            m_resultsGridView.AllowUserToAddRows = false;
            m_resultsGridView.RowHeadersVisible = false;
            m_resultsGridView.DoubleClick += new EventHandler(OnResultDoubleClick);

            // Status strip
            m_statusStrip = new StatusStrip();
            m_statusStrip.Dock = DockStyle.Bottom;
            m_statusLabel = new ToolStripStatusLabel();
            m_statusStrip.Items.Add(m_statusLabel);

            m_splitContainer.Panel1.Controls.Add(previewPanel);
            m_splitContainer.Panel2.Controls.Add(m_resultsGridView);

            // Add MainMenu
            m_mainMenu = new MainMenu(m_core, m_options, m_coreOptions, this, null);
            
            Controls.Add(m_splitContainer);
            Controls.Add(topPanel);
            Controls.Add(m_statusStrip);
            Controls.Add(m_mainMenu);

            FormClosed += new FormClosedEventHandler(OnFormClosed);
        }

        private void OnSelectFileClick(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Image Files|*.bmp;*.jpg;*.jpeg;*.png;*.gif;*.tiff;*.tif;*.webp;*.heif;*.avif;*.jxl|All Files|*.*";
            dialog.Title = "Select Image File";
            dialog.CheckFileExists = true;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string filePath = dialog.FileName;
                        m_currentFilePath = filePath;
                        m_fileNameLabel.Text = Path.GetFileName(filePath);
                    
                    // Load image for preview
                    if (File.Exists(filePath))
                    {
                        Image image = Image.FromFile(filePath);
                        m_previewPictureBox.Image = image;
                        m_searchButton.Enabled = true;
                        UpdateStatus("File loaded. Click 'Search Similar Images' to find similar images.");
                    }
                    else
                    {
                        MessageBox.Show("File not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading image: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    m_previewPictureBox.Image = null;
                    m_searchButton.Enabled = false;
                    m_fileNameLabel.Text = "No file selected";
                }
            }
        }

        private void OnSearchClick(object sender, EventArgs e)
        {
            if (m_previewPictureBox.Image == null)
            {
                MessageBox.Show("Please select an image file first.", "No Image Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                UpdateStatus("Searching for similar images...");
                m_searchButton.Enabled = false;
                Application.DoEvents();

                // Create CoreImageInfo from the selected file
                string filePath = GetSelectedFilePath();
                if (string.IsNullOrEmpty(filePath))
                {
                    MessageBox.Show("Unable to determine file path.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                FileInfo fileInfo = new FileInfo(filePath);
                if (!fileInfo.Exists)
                {
                    MessageBox.Show("File not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Create CoreImageInfo from the selected file
                CoreImageInfo imageInfo = CreateImageInfoFromFile(filePath);

                if (imageInfo == null)
                {
                    MessageBox.Show("Unable to read image information. The image file may be corrupted or unsupported.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Perform search
                CoreResult[] results = m_core.SearchSimilar(imageInfo);

                if (results != null && results.Length > 0)
                {
                    PopulateResults(results);
                    UpdateStatus($"Found {results.Length} similar image(s).");
                }
                else
                {
                    m_resultsGridView.DataSource = null;
                    m_resultsGridView.Columns.Clear();
                    UpdateStatus("No similar images found.");
                    MessageBox.Show("No similar images found.", "Search Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching for similar images: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus("Error: " + ex.Message);
            }
            finally
            {
                m_searchButton.Enabled = true;
            }
        }

        private CoreImageInfo CreateImageInfoFromFile(string filePath)
        {
            try
            {
                FileInfo fileInfo = new FileInfo(filePath);
                if (!fileInfo.Exists)
                    return null;

                // Try to load image to get dimensions
                Image image = null;
                try
                {
                    image = Image.FromFile(filePath);
                }
                catch
                {
                    return null;
                }

                // Create CoreDll.adImageInfoW structure
                CoreDll.adImageInfoW imageInfoW = new CoreDll.adImageInfoW();
                imageInfoW.id = IntPtr.Zero;
                imageInfoW.path = filePath;
                imageInfoW.size = (ulong)fileInfo.Length;
                imageInfoW.time = (ulong)fileInfo.LastWriteTime.ToFileTime();
                imageInfoW.hash = 0;
                imageInfoW.width = (uint)image.Width;
                imageInfoW.height = (uint)image.Height;
                imageInfoW.type = GetImageTypeFromExtension(fileInfo.Extension);
                imageInfoW.blockiness = 0;
                imageInfoW.blurring = 0;
                imageInfoW.jpegPeaks = 0;
                imageInfoW.exifInfo = new CoreDll.adImageExifW();
                imageInfoW.exifInfo.isEmpty = CoreDll.TRUE;

                image.Dispose();

                // Create CoreImageInfo from the structure
                CoreImageInfo imageInfo = new CoreImageInfo(ref imageInfoW);
                return imageInfo;
            }
            catch
            {
                return null;
            }
        }

        private CoreDll.ImageType GetImageTypeFromExtension(string extension)
        {
            switch (extension.ToLower())
            {
                case ".bmp": return CoreDll.ImageType.Bmp;
                case ".jpg":
                case ".jpeg": return CoreDll.ImageType.Jpeg;
                case ".png": return CoreDll.ImageType.Png;
                case ".gif": return CoreDll.ImageType.Gif;
                case ".tiff":
                case ".tif": return CoreDll.ImageType.Tiff;
                case ".webp": return CoreDll.ImageType.Webp;
                case ".heif": return CoreDll.ImageType.Heif;
                case ".avif": return CoreDll.ImageType.Avif;
                case ".jxl": return CoreDll.ImageType.Jxl;
                default: return CoreDll.ImageType.None;
            }
        }

        private string GetSelectedFilePath()
        {
            if (!string.IsNullOrEmpty(m_fileNameLabel.Text) && m_fileNameLabel.Text != "No file selected")
            {
                // Try to find the file in common locations or use OpenFileDialog's last directory
                // For simplicity, we'll store the path when file is selected
                return m_currentFilePath;
            }
            return null;
        }

        private string m_currentFilePath = null;

        private void PopulateResults(CoreResult[] results)
        {
            m_resultsGridView.Columns.Clear();

            // Create columns
            m_resultsGridView.Columns.Add("Path", "Path");
            m_resultsGridView.Columns.Add("FileName", "File Name");
            m_resultsGridView.Columns.Add("Size", "Size");
            m_resultsGridView.Columns.Add("Dimensions", "Dimensions");
            m_resultsGridView.Columns.Add("Difference", "Difference");
            m_resultsGridView.Columns.Add("Type", "Type");

            // Set column widths
            m_resultsGridView.Columns["Path"].Width = 300;
            m_resultsGridView.Columns["FileName"].Width = 150;
            m_resultsGridView.Columns["Size"].Width = 80;
            m_resultsGridView.Columns["Dimensions"].Width = 100;
            m_resultsGridView.Columns["Difference"].Width = 80;
            m_resultsGridView.Columns["Type"].Width = 80;

            // Populate rows
            foreach (CoreResult result in results)
            {
                CoreImageInfo imageInfo = result.second; // Similar image is in second
                string fileName = Path.GetFileName(imageInfo.path);
                string size = FormatFileSize(imageInfo.size);
                string dimensions = $"{imageInfo.width} x {imageInfo.height}";
                string difference = result.difference.ToString("F2");
                string type = imageInfo.GetImageTypeString();

                m_resultsGridView.Rows.Add(
                    imageInfo.path,
                    fileName,
                    size,
                    dimensions,
                    difference,
                    type
                );
            }
        }

        private string FormatFileSize(ulong size)
        {
            if (size < 1024)
                return size + " B";
            else if (size < 1024 * 1024)
                return (size / 1024.0).ToString("F1") + " KB";
            else
                return (size / (1024.0 * 1024.0)).ToString("F1") + " MB";
        }

        private void OnResultDoubleClick(object sender, EventArgs e)
        {
            if (m_resultsGridView.SelectedRows.Count > 0)
            {
                DataGridViewRow row = m_resultsGridView.SelectedRows[0];
                string filePath = row.Cells["Path"].Value.ToString();
                if (File.Exists(filePath))
                {
                    WinForms.ImageOpener.OpenFile(filePath);
                }
            }
        }

        private void UpdateStatus(string message)
        {
            m_statusLabel.Text = message;
            Application.DoEvents();
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            if (m_previewPictureBox.Image != null)
            {
                m_previewPictureBox.Image.Dispose();
            }
            if (m_options.saveProfileOnClosing)
                m_coreOptions.Save(m_options.coreOptionsFileName);
            m_options.Save();
            m_core.Dispose();
        }
    }
}

