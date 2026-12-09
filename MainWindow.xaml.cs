using System;
using System.Collections.Generic;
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

        private List<Ticket> _allTickets = new List<Ticket>();
        private List<Employee> _activeEmployees = new List<Employee>();

        public MainWindow()
        {
            InitializeComponent();
            _db = new Db.DBContext();
            _ticketRepo = new EfTicketRepository(_db);
            _employeeRepo = new EfEmployeeRepository(_db);
            _equipmentRepo = new EfEquipmentRepository(_db);
            _ticketService = new TicketService(_ticketRepo, _employeeRepo, _equipmentRepo);

            FillComboBoxes();
            Loaded += Window_Loaded;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ReloadAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }

        private void FillComboBoxes()
        {
            FilterStatusBox.Items.Add("Все");
            foreach (Status s in Enum.GetValues(typeof(Status)))
            {
                FilterStatusBox.Items.Add(s);
            }
            FilterStatusBox.SelectedIndex = 0;

            FilterPriorityBox.Items.Add("Все");
            foreach (Priority p in Enum.GetValues(typeof(Priority)))
            {
                FilterPriorityBox.Items.Add(p);
            }
            FilterPriorityBox.SelectedIndex = 0;

            NewStatusBox.ItemsSource = Enum.GetValues(typeof(Status));
            NewStatusBox.SelectedIndex = 0;

            CreatePriorityBox.ItemsSource = Enum.GetValues(typeof(Priority));
            CreatePriorityBox.SelectedIndex = 0;
        }

        private async System.Threading.Tasks.Task ReloadAll()
        {
            _allTickets = await _ticketRepo.GetAllAsync();
            TicketsGrid.ItemsSource = _allTickets;

            _activeEmployees = await _employeeRepo.GetAllActiveAsync();
            EmployeesGrid.ItemsSource = _activeEmployees;
            FilterAssigneeBox.ItemsSource = _activeEmployees;
            AssignEmployeeBox.ItemsSource = _activeEmployees;
            CreateAuthorBox.ItemsSource = _activeEmployees;

            if (_activeEmployees.Count > 0)
            {
                CreateAuthorBox.SelectedIndex = 0;
            }

            var equipment = await _equipmentRepo.GetAllActiveAsync();
            CreateEquipmentBox.ItemsSource = equipment;
            if (equipment.Count > 0)
            {
                CreateEquipmentBox.SelectedIndex = 0;
            }

            ApplyFilters();
        }

        private void ApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            List<Ticket> result = new List<Ticket>();
            foreach (Ticket t in _allTickets)
            {
                if (FilterStatusBox.SelectedItem is Status status)
                {
                    if (t.Status != status) continue;
                }
                if (FilterPriorityBox.SelectedItem is Priority priority)
                {
                    if (t.Priority != priority) continue;
                }
                if (FilterAssigneeBox.SelectedItem is Employee emp)
                {
                    if (t.AssigneeId != emp.Id) continue;
                }
                result.Add(t);
            }
            TicketsGrid.ItemsSource = result;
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
                Employee author = CreateAuthorBox.SelectedItem as Employee;
                Equipment eq = CreateEquipmentBox.SelectedItem as Equipment;

                if (author == null || eq == null || CreatePriorityBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите автора, оборудование и приоритет.");
                    return;
                }
                if (CreateTitleBox.Text.Trim() == "")
                {
                    MessageBox.Show("Введите заголовок заявки.");
                    return;
                }

                // Создаем объект из Core
                Ticket ticket = new Ticket();
                ticket.AuthorId = author.Id;
                ticket.EquipmentId = eq.Id;
                ticket.Title = CreateTitleBox.Text.Trim();
                ticket.Description = CreateDescriptionBox.Text.Trim();
                ticket.Priority = (Priority)CreatePriorityBox.SelectedItem;
                ticket.Status = Status.New;

                int id = await _ticketService.CreateTicketAsync(ticket);
                MessageBox.Show("Заявка №" + id + " создана.");

                CreateTitleBox.Clear();
                CreateDescriptionBox.Clear();
                await ReloadAll();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private async void ChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Ticket selected = TicketsGrid.SelectedItem as Ticket;
                if (selected == null)
                {
                    MessageBox.Show("Выберите заявку в таблице.");
                    return;
                }
                if (!(NewStatusBox.SelectedItem is Status newStatus))
                {
                    MessageBox.Show("Выберите новый статус.");
                    return;
                }
                if (_activeEmployees.Count == 0)
                {
                    MessageBox.Show("В системе нет сотрудников.");
                    return;
                }

                int changedBy = _activeEmployees[0].Id;
                await _ticketService.ChangeStatusAsync(selected.Id, newStatus, changedBy);

                MessageBox.Show("Статус заявки №" + selected.Id + " изменён на " + newStatus + ".");
                await ReloadAll();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private async void AssignExecutor_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Ticket selected = TicketsGrid.SelectedItem as Ticket;
                Employee emp = AssignEmployeeBox.SelectedItem as Employee;

                if (selected == null || emp == null)
                {
                    MessageBox.Show("Выберите заявку и исполнителя.");
                    return;
                }

                await _ticketService.AssignExecutorAsync(selected.Id, emp.Id);
                MessageBox.Show("Исполнитель " + emp.FullName + " назначен на заявку №" + selected.Id + ".");
                await ReloadAll();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private async void DeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Employee emp = EmployeesGrid.SelectedItem as Employee;
                if (emp == null)
                {
                    MessageBox.Show("Выберите сотрудника в таблице.");
                    return;
                }

                await _ticketService.SoftDeleteEmployeeAsync(emp.Id);
                MessageBox.Show("Сотрудник " + emp.FullName + " помечен как удалённый.");
                await ReloadAll();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private async void RefreshReports_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadReports();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка отчёта: " + ex.Message);
            }
        }

        private async System.Threading.Tasks.Task LoadReports()
        {
            var stats = await _ticketService.GetStatisticsAsync();
            var overdue = await _ticketService.GetOverdueTicketsAsync();

            string byStatus = "";
            foreach (var pair in stats.CountByStatus)
            {
                byStatus = byStatus + pair.Key + ": " + pair.Value + "; ";
            }

            ReportSummaryText.Text = "Заявок по статусам: " + byStatus + "\n" +
                                     "Среднее время решения: " + stats.AverageResolutionHours + " ч.\n" +
                                     "Всего просрочено (SLA): " + stats.OverdueCount;
            OverdueGrid.ItemsSource = overdue;
        }
    }
}