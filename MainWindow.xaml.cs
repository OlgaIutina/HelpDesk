using System;
using System.Windows;
using HelpDesk.Core;
using Db = HelpDesk.App.Models;


namespace HelpDesk.App
{
    public partial class MainWindow : Window
    {
        private readonly Db.DBContext _db;
        private readonly EfTicketRepository _ticketRepo;
        private readonly EfEmployeeRepository _employeeRepo;
        private readonly EfEquipmentRepository _equipmentRepo;
        private readonly TicketService _ticketService;

        private List<Ticket> _allTickets = new();

        public MainWindow()
        {
            InitializeComponent();

            _db = new Db.DBContext();
            _ticketRepo = new EfTicketRepository(_db);
            _employeeRepo = new EfEmployeeRepository(_db);
            _equipmentRepo = new EfEquipmentRepository(_db);
            _ticketService = new TicketService(_ticketRepo, _employeeRepo, _equipmentRepo);

            InitComboBoxes();
            Loaded += async (_, _) => await ReloadAllAsync();
        }

        private void InitComboBoxes()
        {
            var statuses = Enum.GetValues<Status>();
            var priorities = Enum.GetValues<Priority>();

            FilterStatusBox.Items.Add("Все");
            foreach (var s in statuses) FilterStatusBox.Items.Add(s);
            FilterStatusBox.SelectedIndex = 0;

            FilterPriorityBox.Items.Add("Все");
            foreach (var p in priorities) FilterPriorityBox.Items.Add(p);
            FilterPriorityBox.SelectedIndex = 0;

            NewStatusBox.ItemsSource = statuses;
            NewStatusBox.SelectedIndex = 0;

            CreatePriorityBox.ItemsSource = priorities;
            CreatePriorityBox.SelectedItem = Priority.Normal;
        }

        private async Task ReloadAllAsync()
        {
            try
            {
                _allTickets = await _ticketRepo.GetAllAsync();
                TicketsGrid.ItemsSource = _allTickets;

                var employees = await _employeeRepo.GetAllActiveAsync();
                EmployeesGrid.ItemsSource = employees;
                FilterAssigneeBox.ItemsSource = employees;
                AssignEmployeeBox.ItemsSource = employees;
                CreateAuthorBox.ItemsSource = employees;
                if (employees.Count > 0) CreateAuthorBox.SelectedIndex = 0;

                var equipment = await _equipmentRepo.GetAllActiveAsync();
                CreateEquipmentBox.ItemsSource = equipment;
                if (equipment.Count > 0) CreateEquipmentBox.SelectedIndex = 0;

                await RefreshReportsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            IEnumerable<Ticket> query = _allTickets;

            if (FilterStatusBox.SelectedItem is Status st)
                query = query.Where(t => t.Status == st);

            if (FilterPriorityBox.SelectedItem is Priority pr)
                query = query.Where(t => t.Priority == pr);

            if (FilterAssigneeBox.SelectedItem is Employee emp)
                query = query.Where(t => t.AssigneeId == emp.Id);

            TicketsGrid.ItemsSource = query.ToList();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            FilterStatusBox.SelectedIndex = 0;
            FilterPriorityBox.SelectedIndex = 0;
            FilterAssigneeBox.SelectedItem = null;
            TicketsGrid.ItemsSource = _allTickets;
        }

        private async void CreateTicket_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (CreateAuthorBox.SelectedItem is not Employee author ||
                    CreateEquipmentBox.SelectedItem is not Equipment eq ||
                    CreatePriorityBox.SelectedItem is not Priority priority)
                {
                    MessageBox.Show("Выберите автора, оборудование и приоритет.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var ticket = new Ticket
                {
                    AuthorId = author.Id,
                    EquipmentId = eq.Id,
                    Title = CreateTitleBox.Text,
                    Description = CreateDescriptionBox.Text,
                    Priority = priority
                };

                int id = await _ticketService.CreateTicketAsync(ticket);
                MessageBox.Show($"Заявка №{id} успешно создана!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                CreateTitleBox.Clear();
                CreateDescriptionBox.Clear();
                await ReloadAllAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Системная ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TicketsGrid.SelectedItem is not Ticket selected)
                {
                    MessageBox.Show("Выберите заявку в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var newStatus = (Status)NewStatusBox.SelectedItem;
                await _ticketService.ChangeStatusAsync(selected.Id, newStatus, changedBy: 1);

                MessageBox.Show($"Статус заявки №{selected.Id} изменён на {newStatus}.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                await ReloadAllAsync();
            }
            catch (Exception ex) when (ex is DomainException or NotFoundException)
            {
                MessageBox.Show(ex.Message, "Операция отклонена", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void AssignExecutor_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TicketsGrid.SelectedItem is not Ticket selected || AssignEmployeeBox.SelectedItem is not Employee emp)
                {
                    MessageBox.Show("Выберите заявку и исполнителя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await _ticketService.AssignExecutorAsync(selected.Id, emp.Id);
                MessageBox.Show($"Исполнитель {emp.FullName} назначен на заявку №{selected.Id}.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                await ReloadAllAsync();
            }
            catch (Exception ex) when (ex is DomainException or NotFoundException)
            {
                MessageBox.Show(ex.Message, "Операция отклонена", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void DeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (EmployeesGrid.SelectedItem is not Employee emp)
                {
                    MessageBox.Show("Выберите сотрудника в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await _ticketService.SoftDeleteEmployeeAsync(emp.Id);
                MessageBox.Show($"Сотрудник {emp.FullName} помечен как удалённый.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                await ReloadAllAsync();
            }
            catch (Exception ex) when (ex is DomainException or NotFoundException)
            {
                MessageBox.Show(ex.Message, "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void RefreshReports_Click(object sender, RoutedEventArgs e) => await RefreshReportsAsync();

        private async Task RefreshReportsAsync()
        {
            
            var stats = await _ticketService.GetStatisticsAsync();
            var overdue = await _ticketService.GetOverdueTicketsAsync();

            var byStatusText = string.Join(", ", stats.CountByStatus.Select(kv => $"{kv.Key}: {kv.Value}"));
            ReportSummaryText.Text =
                $"Заявок по статусам: {byStatusText}\n" +
                $"Среднее время решения: {stats.AverageResolutionHours} ч.\n" +
                $"Всего просрочено (SLA): {stats.OverdueCount}";

            OverdueGrid.ItemsSource = overdue;
        }
    }
}