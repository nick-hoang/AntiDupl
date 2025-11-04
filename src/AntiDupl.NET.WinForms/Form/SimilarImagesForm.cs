/*
* AntiDupl.NET Program (http://ermig1979.github.io/AntiDupl).
*
* Copyright (c) 2002-2018 Yermalayeu Ihar.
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
using System.Text;
using System.Windows.Forms;
using System.IO;
using AntiDupl.NET.Core;

namespace AntiDupl.NET.WinForms
{
    public partial class SimilarImagesForm : Form
    {
        private CoreLib m_core;
        private CoreResult[] m_results;

        public SimilarImagesForm(CoreLib core, CoreResult[] results)
        {
            InitializeComponent();
            m_core = core;
            m_results = results;
            PopulateResults();
        }

        private void PopulateResults()
        {
            if (m_results == null)
                return;

            flowLayoutPanel.SuspendLayout();
            foreach (CoreResult result in m_results)
            {
                // Create a panel to hold the picture and label
                Panel imagePanel = new Panel();
                imagePanel.Width = 150;
                imagePanel.Height = 180;
                imagePanel.Margin = new Padding(5);
                imagePanel.BorderStyle = BorderStyle.FixedSingle;

                // Create PictureBox for the image
                PictureBox pictureBox = new PictureBox();
                pictureBox.Width = 140;
                pictureBox.Height = 140;
                pictureBox.Location = new Point(5, 5);
                pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                pictureBox.BorderStyle = BorderStyle.Fixed3D;
                pictureBox.DoubleClick += new EventHandler(OnImageDoubleClick);

                // Load the image
                try
                {
                    if (File.Exists(result.second.path))
                    {
                        pictureBox.Image = new Bitmap(result.second.path);
                    }
                }
                catch
                {
                    // If image can't be loaded, leave it empty
                }

                // Create label for file name
                Label fileNameLabel = new Label();
                fileNameLabel.Text = Path.GetFileName(result.second.path);
                fileNameLabel.Location = new Point(5, 150);
                fileNameLabel.Width = 140;
                fileNameLabel.Height = 25;
                fileNameLabel.TextAlign = ContentAlignment.TopCenter;
                fileNameLabel.AutoEllipsis = true;

                // Store the image info in the pictureBox tag
                pictureBox.Tag = result.second;

                imagePanel.Controls.Add(pictureBox);
                imagePanel.Controls.Add(fileNameLabel);
                flowLayoutPanel.Controls.Add(imagePanel);
            }
            flowLayoutPanel.ResumeLayout();
        }

        private void OnImageDoubleClick(object sender, EventArgs e)
        {
            PictureBox pictureBox = sender as PictureBox;
            if (pictureBox != null && pictureBox.Tag is CoreImageInfo)
            {
                CoreImageInfo imageInfo = (CoreImageInfo)pictureBox.Tag;
                ImageOpener.OpenFile(imageInfo.path);
            }
        }
    }
}

