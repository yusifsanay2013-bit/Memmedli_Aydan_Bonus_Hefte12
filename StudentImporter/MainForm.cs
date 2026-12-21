using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace StudentImporter
{
    public class MainForm : Form
    {
        private readonly List<string> _emails = new List<string>();
        private readonly Button _btnLoad;
        private readonly Label _lblStatus;
        private readonly DataGridView _dgvStudents;
        private readonly ListBox _lstErrors;

        public MainForm()
        {
            Text = "Tələbə siyahısı idxalçısı";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 1050;
            Height = 620;
            MinimumSize = new System.Drawing.Size(760, 420);

            _btnLoad = new Button
            {
                Name = "btnLoad",
                Text = "Faylı yüklə",
                AutoSize = true,
                Margin = new Padding(8)
            };
            _btnLoad.Click += btnLoad_Click;

            _lblStatus = new Label
            {
                Name = "lblStatus",
                Text = "Yükləməyə hazırdır",
                AutoSize = true,
                Margin = new Padding(12, 12, 8, 8)
            };

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                WrapContents = false,
                Padding = new Padding(4)
            };
            toolbar.Controls.Add(_btnLoad);
            toolbar.Controls.Add(_lblStatus);

            _dgvStudents = new DataGridView
            {
                Name = "dgvStudents",
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            _lstErrors = new ListBox
            {
                Name = "lstErrors",
                Dock = DockStyle.Fill,
                HorizontalScrollbar = true
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(8)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(CreateSection("Düzgün tələbələr", _dgvStudents), 0, 0);
            content.Controls.Add(CreateSection("Xətalı elementlər", _lstErrors), 1, 0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(content, 0, 1);
            Controls.Add(layout);
        }

        private static Control CreateSection(string title, Control content)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
            var heading = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 26,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            panel.Controls.Add(content);
            panel.Controls.Add(heading);
            return panel;
        }

        private Student Validate(StudentDto dto)
        {
            if (dto == null)
                throw new ArgumentException("Element boşdur.");

            if (string.IsNullOrWhiteSpace(dto.Email))
                throw new ArgumentException("E-poçt boşdur.");

            int age;
            if (!int.TryParse(dto.Age, out age))
                throw new InvalidAgeException("Yaş ədəd deyil: " + dto.Age);

            if (age < 16 || age > 60)
                throw new InvalidAgeException("Yaş 16-60 aralığında olmalıdır: " + age);

            string email = dto.Email.Trim();
            if (_emails.Contains(email))
                throw new DuplicateEmailException(email);

            _emails.Add(email);
            return new Student { Name = dto.Name, Age = age, Email = email };
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            _lblStatus.Text = "Yüklənir...";
            _lstErrors.Items.Clear();
            _emails.Clear();
            _dgvStudents.DataSource = null;

            var students = new List<Student>();
            try
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "students.json");
                string json = File.ReadAllText(filePath);
                List<StudentDto> items = JsonConvert.DeserializeObject<List<StudentDto>>(json);

                if (items == null)
                    items = new List<StudentDto>();

                for (int i = 0; i < items.Count; i++)
                {
                    try
                    {
                        students.Add(Validate(items[i]));
                    }
                    catch (InvalidAgeException ex)
                    {
                        AddError(i, ex);
                    }
                    catch (DuplicateEmailException ex)
                    {
                        AddError(i, ex);
                    }
                    catch (ArgumentException ex)
                    {
                        AddError(i, ex);
                    }
                }

                _dgvStudents.DataSource = students;
                _lblStatus.Text = "Hazırdır: " + students.Count + " düzgün, " +
                                  _lstErrors.Items.Count + " xətalı element";
            }
            catch (FileNotFoundException)
            {
                ShowLoadError("students.json faylı tapılmadı.");
            }
            catch (JsonException ex)
            {
                ShowLoadError("JSON faylı düzgün deyil: " + ex.Message);
            }
            catch (IOException ex)
            {
                ShowLoadError("Faylı oxumaq mümkün olmadı: " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowLoadError("Fayla giriş icazəsi yoxdur: " + ex.Message);
            }
            finally
            {
                _lblStatus.Text += " (əməliyyat bitdi)";
            }
        }

        private void AddError(int index, Exception exception)
        {
            _lstErrors.Items.Add("Element " + (index + 1) + ": " + exception.Message);
        }

        private void ShowLoadError(string message)
        {
            MessageBox.Show(message, "Xəta", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblStatus.Text = "Xəta";
        }
    }
}
