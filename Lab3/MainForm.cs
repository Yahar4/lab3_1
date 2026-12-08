using System.ComponentModel;
using System.Resources;
using System.Runtime.InteropServices.Marshalling;
using System.Xml.Serialization;

namespace Lab3
{
    public partial class MainForm : Form
    {
        private BindingList<BrandBase> brands = new BindingList<BrandBase>();
        private BrandBase shownBrand;
        private bool loading;
        private bool closing;
        private bool swaping;


        public MainForm()
        {
            InitializeComponent();
            PeerServer.Start();
            lblPeerInfo.Text = "Port: " + PeerServer.Port;
            brands.Add(new PassengerBrand { BrandName = "Toyota", ModelName = "Camry", Power = 181, MaxSpeed = 210 });
            brands.Add(new TruckBrand { BrandName = "Камаз", ModelName = "5490", Power = 400, MaxSpeed = 110 });

            bsBrands.DataSource = brands;
            dgvBrands.DataSource = bsBrands;

            dgvBrands.CellFormatting += dgvBrands_CellFormatting;
            dgvBrands.CurrentCellDirtyStateChanged += dgvBrands_CurrentCellDirtyStateChaged;
            dgvBrands.CellValueChanged += dgvBrands_CellValueChanged;
            dgvBrands.DataError += (s, e) => e.ThrowException = false;
            dgvBrands.SelectionChanged += dgvBrands_SelectionChanged;
            timerProgress.Tick += timerProgress_Tick;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            brands.Add(new PassengerBrand());
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvBrands.CurrentRow?.DataBoundItem is BrandBase b)
            {
                brands.Remove(b);
                Loader.Forget(b);
            }
        }

        private void saveListToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (saveFileDialog1.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            var data = new BrandsData { Items = new List<BrandBase>(brands) };
            var serializer = new XmlSerializer(typeof(BrandsData));
            using (var fs = new FileStream(saveFileDialog1.FileName, FileMode.Create))
                serializer.Serialize(fs, data);
        }

        private void loadListToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                var serializer = new XmlSerializer(typeof(BrandsData));
                BrandsData data;
                using (var fs = new FileStream(openFileDialog1.FileName, FileMode.Open))
                    data = (BrandsData)serializer.Deserialize(fs);
                ClearCars();
                Loader.ClearAll();
                brands = new BindingList<BrandBase>(data.Items);
                bsBrands.DataSource = brands;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить файл: " + ex.Message);
            }
        }

        private void exit1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void timerProgress_Tick(object? sender, EventArgs e)
        {
            progressBar.Value = Loader.getProgress();
        }

        private void dgvBrands_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvBrands.Rows.Count)
            {
                return;
            }

            var brand = dgvBrands.Rows[e.RowIndex].DataBoundItem as BrandBase;
            if (brand == null)
            {
                return;
            }

            bool truck = brand is TruckBrand;
            e.CellStyle.BackColor = truck ? Color.FromArgb(255, 235, 200) : Color.FromArgb(215, 240, 255);
            e.CellStyle.SelectionBackColor = truck ? Color.Orange : Color.SteelBlue;

            if (e.ColumnIndex == colType.Index)
            {
                e.Value = brand.TypeName;
            }
        }

        private void dgvBrands_SelectionChanged(object? sender, EventArgs e)
        {
            if (closing || loading || swaping || IsDisposed)
            {
                return;
            }

            if (dgvBrands.SelectedRows.Count == 0)
            {
                ClearCars();
                return;
            }

            var row = dgvBrands.SelectedRows[0];
            row.Tag = row.DataBoundItem;
            ShowCars((BrandBase)row.Tag);
        }

        private void dgvBrands_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (closing || IsDisposed)
            {
                return;
            }
            if (e.RowIndex < 0 || e.ColumnIndex != colType.Index)
            {
                return;
            }
            if (e.ColumnIndex != colType.Index)
            {
                return;
            }

            var old = dgvBrands.Rows[e.RowIndex].DataBoundItem as BrandBase;
            string chosen = dgvBrands.Rows[e.RowIndex].Cells[e.ColumnIndex].Value as string;
            if (old == null || chosen == null || chosen == old.TypeName)
            {
                return;
            }

            BrandBase nb = (chosen == TruckBrand.Name) ? (BrandBase)new TruckBrand() : new PassengerBrand();

            nb.CopyFrom(old);

            int idx = e.RowIndex;

            BeginInvoke(new Action(() =>
            {
                if (closing || IsDisposed)
                {
                    return;
                }

                int idx = brands.IndexOf(old);
                if (idx < 0)
                {
                    return;
                }

                swaping = true;
                try
                {
                    dgvBrands.EndEdit();
                    dgvBrands.CurrentCell = null;

                    brands[idx] = nb;
                    if (idx < dgvBrands.Rows.Count)
                    {
                        dgvBrands.Rows[idx].Selected = true;
                        dgvBrands.Rows[idx].Tag = nb;
                    }
                }
                finally
                {
                    swaping = false;
                }

                ShowCars(nb);
            }));
        }

        private void dgvBrands_CurrentCellDirtyStateChaged(object? sender, EventArgs e)
        {
            if (dgvBrands.IsCurrentCellDirty && dgvBrands.CurrentCell is DataGridViewComboBoxCell)
            {
                dgvBrands.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void ClearCars()
        {
            shownBrand = null;
            dgvCars.Rows.Clear();
            dgvCars.Columns.Clear();
            lblCars.Text = "Автомобили марки:";
        }

        private async Task ShowCars(BrandBase brand)
        {
            if (brand == null || brand == shownBrand || loading)
            {
                return;
            }

            shownBrand = brand;
            loading = true;
            dgvBrands.Enabled = false;
            btnAdd.Enabled = false;
            btnDelete.Enabled = false;

            timerProgress.Start();

            PrepareGrid(brand);

            Loader.CarGenerated += OnCarGenerated;

            progressBar.Value = 0;

            List<Car> cars;
            try
            {
                cars = await Task.Run(() => Loader.load(brand));
            }
            finally
            {
                timerProgress.Stop();
                progressBar.Value = 100;

                loading = false;

                dgvBrands.Enabled = true;
                btnAdd.Enabled = true;
                btnDelete.Enabled = true;

                lblPeerInfo.Text = $"Port: {PeerServer.Port}, Source:{Loader.LastSource}, Error:{TrackerClient.LastError}"; 
            }

            if (dgvCars.Rows.Count != cars.Count)
            {
                PrepareGrid(brand);
                foreach (var car in cars)
                {
                    AddCar(car);
                }
            }
        }

        private void PrepareGrid(BrandBase brand)
        {
            dgvCars.Rows.Clear();
            dgvCars.Columns.Clear();
            dgvCars.Tag = brand;
            lblCars.Text = $"Автомобили марки: {brand.BrandName} {brand.ModelName}";

            dgvCars.Columns.Add("colReg", "Регистрационный номер");

            if (brand is TruckBrand)
            {
                dgvCars.Columns.Add("colWheels", "Количество колес");
                dgvCars.Columns.Add("colVolume", "Объем кузова");

            }
            else
            {
                dgvCars.Columns.Add("colMedia", "Мультимедиа");
                dgvCars.Columns.Add("colAirbags", "Кол-во подушек безопасности");
            }
        }

        private void AddCar(Car car)
        {
            if (car is TruckCar t)
            {
                dgvCars.Rows.Add(t.RegNumber, t.Wheels, t.BodyVolume);
            }
            else if (car is PassengerCar p)
            {
                dgvCars.Rows.Add(p.RegNumber, p.MediaName, p.Airbags);
            }

            dgvCars.FirstDisplayedScrollingRowIndex = dgvCars.Rows.Count - 1;
        }

        private void OnCarGenerated(Car car)
        {
            if (closing || IsDisposed)
            {
                return;
            }

            BeginInvoke(new Action(() =>
            {
                if (closing || IsDisposed)
                {
                    return;
                }
                if (dgvCars.Tag != shownBrand)
                {
                    return;
                }

                AddCar(car);
            }));
        }

        private void btnClearCache_Click(object sender, EventArgs e)
        {
            Loader.ClearAll();
            ClearCars();
        }
    }
}
