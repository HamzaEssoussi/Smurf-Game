using SmurfGameUI.Forms;

namespace SmurfGameUI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            // Boucle principale : sélection → jeu → recommencer ou quitter
            while (true)
            {
                using var selectionForm = new SelectionForm();
                var result = selectionForm.ShowDialog();

                if (result != DialogResult.OK || selectionForm.SelectedSmurf == null)
                    break;

                var chosenSmurf = selectionForm.SelectedSmurf;
                chosenSmurf.Health = chosenSmurf.MaxHealth;

                using var gameForm = new GameForm(chosenSmurf);
                gameForm.ShowDialog();

                var again = MessageBox.Show(
                    "Voulez-vous rejouer ?",
                    "SmurfGame",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (again != DialogResult.Yes)
                    break;
            }
        }
    }
}
