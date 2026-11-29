using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KvizJatek
{
    public partial class MainWindow : Window
    {
        private readonly AdatbazisKezelo _db = new();
        private readonly MediaPlayer _zeneLejatszo = new();
        private bool _zeneSzol = true;
        private List<Kerdes> _aktualisKerdesek = new();
        private int _aktualisIndex = 0;
        private int _helyesValaszok = 0;
        private bool _jatekFut = false;

        public MainWindow()
        {
            InitializeComponent();
            HatterzeneInditasa();
            try
            {
                _db.AdatbazisInicializalasa();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Adatbázis inicializálási hiba:\n{ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            AdatokFrissitese();
            UjJatekInditasa();
        }

        private void HatterzeneInditasa()
        {
            string zeneUtvonal = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Zene", "zene.mp3");
            if (!File.Exists(zeneUtvonal)) return;

            _zeneLejatszo.Open(new Uri(zeneUtvonal, UriKind.Absolute));
            _zeneLejatszo.Volume = 0.3;
            _zeneLejatszo.MediaEnded += (s, e) =>
            {
                _zeneLejatszo.Position = TimeSpan.Zero;
                _zeneLejatszo.Play();
            };
            _zeneLejatszo.Play();
        }

        private void BtnZene_Click(object sender, RoutedEventArgs e)
        {
            if (_zeneSzol)
            {
                _zeneLejatszo.Pause();
                btnZene.Content = "Zene: KI";
                _zeneSzol = false;
            }
            else
            {
                _zeneLejatszo.Play();
                btnZene.Content = "Zene: BE";
                _zeneSzol = true;
            }
        }

        private void AdatokFrissitese()
        {
            try
            {
                dgKerdesek.ItemsSource = _db.KerdesekLekerese(kereses: txtKeresesKerdes.Text);
                var jatekosok = _db.JatekosokLekerese(kereses: txtKeresesJatekos.Text);
                dgJatekosok.ItemsSource = jatekosok;
                cmbEredmenyJatekos.ItemsSource = _db.JatekosokLekerese();
                dgEredmenyek.ItemsSource = _db.EredmenyekLekerese(kereses: txtKeresesEredmeny.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Adatbázis kapcsolódási hiba:\n{ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        //jatek logika

        private void BtnUjJatek_Click(object sender, RoutedEventArgs e) => UjJatekInditasa();

        private void UjJatekInditasa()
        {
            try
            {
                _aktualisKerdesek = _db.KerdesekLekerese(keverve: true);
            }
            catch
            {
                return;
            }

            if (_aktualisKerdesek.Count == 0)
            {
                txtKerdes.Text = "Nincs kérdés az adatbázisban! Adj hozzá a Kérdések kezelése fülön.";
                imgKerdes.Visibility = Visibility.Collapsed;
                txtNincsKep.Text = "Nincs kép";
                txtNincsKep.Visibility = Visibility.Visible;
                ValaszGombokAllapota(false);
                return;
            }

            _aktualisIndex = 0;
            _helyesValaszok = 0;
            _jatekFut = true;
            KovetkezoKerdesMegjelenitese();
        }

        private void KovetkezoKerdesMegjelenitese()
        {
            txtPontszam.Text = $"Kérdés: {_aktualisIndex + 1}/{_aktualisKerdesek.Count} | Helyes: {_helyesValaszok}";
            var kerdes = _aktualisKerdesek[_aktualisIndex];

            txtKerdes.Text = kerdes.KerdesSzoveg;
            btnA.Content = $"A: {kerdes.ValaszA}";
            btnB.Content = $"B: {kerdes.ValaszB}";
            btnC.Content = $"C: {kerdes.ValaszC}";
            btnD.Content = $"D: {kerdes.ValaszD}";

            KepBetoltese(kerdes.KepNev);
            ValaszGombokAllapota(true);
        }

        private void KepBetoltese(string? kepNev)
        {
            if (string.IsNullOrWhiteSpace(kepNev))
            {
                imgKerdes.Source = null;
                imgKerdes.Visibility = Visibility.Collapsed;
                txtNincsKep.Text = "Nincs kép ehhez a kérdéshez";
                txtNincsKep.Visibility = Visibility.Visible;
                return;
            }
               
            //kepek keresese
            string exeMappa = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
            string kulsoUtvonal = Path.Combine(exeMappa, "Kepek", kepNev);

            string belsoUtvonal = Path.Combine(AppContext.BaseDirectory, "Kepek", kepNev);

            string? talaltUtvonal = File.Exists(kulsoUtvonal) ? kulsoUtvonal
                                  : File.Exists(belsoUtvonal) ? belsoUtvonal
                                  : File.Exists(kepNev) ? kepNev
                                  : null;

            if (talaltUtvonal != null)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(talaltUtvonal, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                imgKerdes.Source = bitmap;
                imgKerdes.Visibility = Visibility.Visible;
                txtNincsKep.Visibility = Visibility.Collapsed;
            }
            else
            {
                imgKerdes.Source = null;
                imgKerdes.Visibility = Visibility.Collapsed;
                txtNincsKep.Text = $"A kép nem található:\nKepek\\{kepNev}";
                txtNincsKep.Visibility = Visibility.Visible;
            }
        }

        private void ValaszGomb_Click(object sender, RoutedEventArgs e)
        {
            if (!_jatekFut || sender is not Button gomb) return;

            string valasztott = gomb.Tag?.ToString() ?? "";
            var aktualisKerdes = _aktualisKerdesek[_aktualisIndex];

            if (valasztott == aktualisKerdes.HelyesValasz)
            {
                _helyesValaszok++;
            }

            _aktualisIndex++;

            if (_aktualisIndex < _aktualisKerdesek.Count)
                KovetkezoKerdesMegjelenitese();
            else
                JatekVege();
        }

        private void JatekVege()
        {
            _jatekFut = false;
            ValaszGombokAllapota(false);

            int osszes = _aktualisKerdesek.Count;
            int hibas = osszes - _helyesValaszok;
            double szazalek = osszes > 0 ? Math.Round((double)_helyesValaszok / osszes * 100, 1) : 0;

            txtPontszam.Text = $"Végeredmény: {_helyesValaszok}/{osszes} ({szazalek}%)";

            string statisztika =
                $"Statisztikád:\n\n" +
                $"• Összes kérdés: {osszes}\n" +
                $"• Helyes válaszok: {_helyesValaszok}\n" +
                $"• Hibás válaszok: {hibas}\n" +
                $"• Eredmény: {szazalek}%\n\n";

            try
            {
                _db.EredmenyMenteseJatekbol(txtJatekosNev.Text, _helyesValaszok);
                AdatokFrissitese();
                MessageBox.Show(statisztika, "Kvíz statisztika", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nem sikerült menteni az eredményt:\n{ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ValaszGombokAllapota(bool engedelyezve)
        {
            btnA.IsEnabled = engedelyezve;
            btnB.IsEnabled = engedelyezve;
            btnC.IsEnabled = engedelyezve;
            btnD.IsEnabled = engedelyezve;
        }

        // kerdesek keresese

        private void TxtKeresesKerdes_TextChanged(object sender, TextChangedEventArgs e)
        {
            dgKerdesek.ItemsSource = _db.KerdesekLekerese(kereses: txtKeresesKerdes.Text);
        }

        private void DgKerdesek_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgKerdesek.SelectedItem is not Kerdes k) return;

            txtKerdesSzoveg.Text = k.KerdesSzoveg;
            txtValaszA.Text = k.ValaszA;
            txtValaszB.Text = k.ValaszB;
            txtValaszC.Text = k.ValaszC;
            txtValaszD.Text = k.ValaszD;
            txtKepNev.Text = k.KepNev ?? string.Empty;
            cmbHelyesValasz.SelectedIndex = k.HelyesValasz switch { "A" => 0, "B" => 1, "C" => 2, "D" => 3, _ => 0 };
        }

        private void BtnHozzaadas_Click(object sender, RoutedEventArgs e)
        {
            if (!KerdesMezokEllenorzese()) return;
            _db.KerdesHozzaadasa(UrlapbolKerdes());
            AdatokFrissitese();
            KerdesMezokUritese();
        }

        private void BtnModositas_Click(object sender, RoutedEventArgs e)
        {
            if (dgKerdesek.SelectedItem is not Kerdes kivalasztott)
            {
                MessageBox.Show("Előbb válassz ki egy kérdést a táblázatból!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!KerdesMezokEllenorzese()) return;

            var modositott = UrlapbolKerdes();
            modositott.Id = kivalasztott.Id;
            _db.KerdesModositasa(modositott);
            AdatokFrissitese();
            KerdesMezokUritese();
        }

        private void BtnTorles_Click(object sender, RoutedEventArgs e)
        {
            if (dgKerdesek.SelectedItem is not Kerdes kivalasztott) return;
            if (MessageBox.Show($"Biztosan törlöd ezt a kérdést?\n\n\"{kivalasztott.KerdesSzoveg}\"", "Törlés", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _db.KerdesTorlese(kivalasztott.Id);
                AdatokFrissitese();
                KerdesMezokUritese();
            }
        }

        private void BtnMezokUritese_Click(object sender, RoutedEventArgs e) => KerdesMezokUritese();

        private bool KerdesMezokEllenorzese()
        {
            if (string.IsNullOrWhiteSpace(txtKerdesSzoveg.Text) || string.IsNullOrWhiteSpace(txtValaszA.Text) ||
                string.IsNullOrWhiteSpace(txtValaszB.Text) || string.IsNullOrWhiteSpace(txtValaszC.Text) || string.IsNullOrWhiteSpace(txtValaszD.Text))
            {
                MessageBox.Show("A kérdés és a 4 válasz mezőt kötelező kitölteni!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private Kerdes UrlapbolKerdes() => new()
        {
            KerdesSzoveg = txtKerdesSzoveg.Text.Trim(),
            ValaszA = txtValaszA.Text.Trim(),
            ValaszB = txtValaszB.Text.Trim(),
            ValaszC = txtValaszC.Text.Trim(),
            ValaszD = txtValaszD.Text.Trim(),
            HelyesValasz = (cmbHelyesValasz.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "A",
            KepNev = string.IsNullOrWhiteSpace(txtKepNev.Text) ? null : txtKepNev.Text.Trim()
        };

        private void KerdesMezokUritese()
        {
            txtKerdesSzoveg.Clear();
            txtValaszA.Clear();
            txtValaszB.Clear();
            txtValaszC.Clear();
            txtValaszD.Clear();
            txtKepNev.Clear();
            cmbHelyesValasz.SelectedIndex = 0;
            dgKerdesek.SelectedItem = null;
        }

        // jatekosok keresese

        private void TxtKeresesJatekos_TextChanged(object sender, TextChangedEventArgs e)
        {
            dgJatekosok.ItemsSource = _db.JatekosokLekerese(kereses: txtKeresesJatekos.Text);
        }

        private void DgJatekosok_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgJatekosok.SelectedItem is not Jatekos j) return;
            txtJatekosAdatNev.Text = j.Nev;
        }

        private void BtnJatekosHozzaadas_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtJatekosAdatNev.Text))
            {
                MessageBox.Show("A játékos neve kötelező!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _db.JatekosHozzaadasa(new Jatekos { Nev = txtJatekosAdatNev.Text.Trim() });
            AdatokFrissitese();
            JatekosMezokUritese();
        }

        private void BtnJatekosModositas_Click(object sender, RoutedEventArgs e)
        {
            if (dgJatekosok.SelectedItem is not Jatekos kivalasztott)
            {
                MessageBox.Show("Válassz ki egy játékost a táblázatból!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtJatekosAdatNev.Text)) return;

            _db.JatekosModositasa(new Jatekos { Id = kivalasztott.Id, Nev = txtJatekosAdatNev.Text.Trim() });
            AdatokFrissitese();
            JatekosMezokUritese();
        }

        private void BtnJatekosTorles_Click(object sender, RoutedEventArgs e)
        {
            if (dgJatekosok.SelectedItem is not Jatekos kivalasztott) return;
            if (MessageBox.Show($"Biztosan törlöd {kivalasztott.Nev} játékost és minden eredményét?", "Törlés", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _db.JatekosTorlese(kivalasztott.Id);
                AdatokFrissitese();
                JatekosMezokUritese();
            }
        }

        private void BtnJatekosUritese_Click(object sender, RoutedEventArgs e) => JatekosMezokUritese();

        private void JatekosMezokUritese()
        {
            txtJatekosAdatNev.Clear();
            dgJatekosok.SelectedItem = null;
        }

        // eredemeny tablazat

        private void TxtKeresesEredmeny_TextChanged(object sender, TextChangedEventArgs e)
        {
            dgEredmenyek.ItemsSource = _db.EredmenyekLekerese(kereses: txtKeresesEredmeny.Text);
        }

        private void DgEredmenyek_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgEredmenyek.SelectedItem is not Eredmeny er) return;
            cmbEredmenyJatekos.SelectedValue = er.JatekosId;
            txtEredmenyPont.Text = er.HelyesValaszokSzama.ToString();
        }

        private void BtnEredmenyHozzaadas_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEredmenyJatekos.SelectedValue is not int jatekosId || !int.TryParse(txtEredmenyPont.Text, out int pont) || pont < 0)
            {
                MessageBox.Show("Válassz játékost és adj meg érvényes pontszámot!", "Hibás adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _db.EredmenyHozzaadasa(jatekosId, pont);
            AdatokFrissitese();
            EredmenyMezokUritese();
        }

        private void BtnEredmenyModositas_Click(object sender, RoutedEventArgs e)
        {
            if (dgEredmenyek.SelectedItem is not Eredmeny kivalasztott)
            {
                MessageBox.Show("Válassz ki egy eredményt a táblázatból!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (cmbEredmenyJatekos.SelectedValue is not int jatekosId || !int.TryParse(txtEredmenyPont.Text, out int pont) || pont < 0) return;

            _db.EredmenyModositasa(kivalasztott.Id, jatekosId, pont);
            AdatokFrissitese();
            EredmenyMezokUritese();
        }

        private void BtnEredmenyTorles_Click(object sender, RoutedEventArgs e)
        {
            if (dgEredmenyek.SelectedItem is not Eredmeny kivalasztott) return;
            _db.EredmenyTorlese(kivalasztott.Id);
            AdatokFrissitese();
            EredmenyMezokUritese();
        }

        private void BtnEredmenyUritese_Click(object sender, RoutedEventArgs e) => EredmenyMezokUritese();

        private void EredmenyMezokUritese()
        {
            cmbEredmenyJatekos.SelectedIndex = -1;
            txtEredmenyPont.Clear();
            dgEredmenyek.SelectedItem = null;
        }
    }
}