import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { ApiService } from './api.service';
import { FocusTask, Priority, TaskDetails, TaskEvent, TaskFilters, TaskInput, TodayResult } from './models';

@Component({
  selector: 'app-root',
  imports: [CommonModule, FormsModule],
  styleUrl: './app.css',
  templateUrl: './focus.html',
})
export class App implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private timer?: ReturnType<typeof setInterval>;

  page = signal<'today' | 'tasks'>('today');
  today = signal<TodayResult | null>(null);
  tasks = signal<FocusTask[]>([]);
  selected = signal<TaskDetails | null>(null);
  formOpen = signal(false);
  editingId = signal<string | null>(null);
  busy = signal(false);
  notice = signal('');
  error = signal('');

  filters: TaskFilters = { status: 'all', priority: 'all', archived: false, dateField: 'plannedDate', from: '', to: '' };
  form: TaskInput = this.emptyForm();

  ngOnInit(): void {
    void this.refresh();
    this.timer = setInterval(() => void this.refresh(), 60_000);
  }

  ngOnDestroy(): void { if (this.timer) clearInterval(this.timer); }

  private emptyForm(): TaskInput {
    return { title: '', description: '', plannedDate: null, deadline: null, priority: 'low', durationMinutes: null };
  }

  async refresh(): Promise<void> {
    try {
      const [today, tasks] = await Promise.all([
        firstValueFrom(this.api.today()), firstValueFrom(this.api.list(this.filters))
      ]);
      this.today.set(today);
      this.tasks.set(tasks);
      this.error.set('');
      const id = this.selected()?.task.id;
      if (id) await this.openDetails(id);
    } catch (error) { this.showError(error); }
  }

  async applyFilters(): Promise<void> {
    try {
      this.tasks.set(await firstValueFrom(this.api.list(this.filters)));
      this.error.set('');
    } catch (error) { this.showError(error); }
  }

  showPage(page: 'today' | 'tasks'): void {
    this.page.set(page);
    this.closePanel();
    void this.refresh();
  }

  async openDetails(id: string): Promise<void> {
    try {
      this.selected.set(await firstValueFrom(this.api.details(id)));
      this.formOpen.set(false);
      this.error.set('');
    } catch (error) { this.showError(error); }
  }

  openCreate(): void {
    this.selected.set(null);
    this.editingId.set(null);
    this.form = this.emptyForm();
    this.formOpen.set(true);
    this.error.set('');
  }

  openEdit(task: FocusTask): void {
    if (task.archived || task.status !== 'pending') return;
    this.editingId.set(task.id);
    this.form = {
      title: task.title, description: task.description ?? '', plannedDate: task.plannedDate,
      deadline: task.deadline, priority: task.priority, durationMinutes: task.durationMinutes
    };
    this.formOpen.set(true);
    this.error.set('');
  }

  closePanel(): void {
    this.selected.set(null);
    this.formOpen.set(false);
    this.editingId.set(null);
  }

  async save(): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      const input: TaskInput = {
        ...this.form,
        plannedDate: this.form.plannedDate || null,
        deadline: this.form.deadline || null,
        durationMinutes: this.form.durationMinutes === null || this.form.durationMinutes === undefined || this.form.durationMinutes === ('' as unknown as number)
          ? null : Number(this.form.durationMinutes)
      };
      const id = this.editingId();
      const task = await firstValueFrom(id ? this.api.update(id, input) : this.api.create(input));
      this.formOpen.set(false);
      this.editingId.set(null);
      this.notice.set(id ? 'Tarefa atualizada.' : 'Tarefa criada.');
      await this.refresh();
      await this.openDetails(task.id);
    } catch (error) { this.showError(error); }
    finally { this.busy.set(false); }
  }

  async action(task: FocusTask, action: 'complete' | 'reopen' | 'archive' | 'restore'): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      await firstValueFrom(this.api[action](task.id));
      this.notice.set({ complete: 'Tarefa concluída.', reopen: 'Tarefa reaberta.', archive: 'Tarefa arquivada.', restore: 'Tarefa restaurada.' }[action]);
      await this.refresh();
    } catch (error) { this.showError(error); }
    finally { this.busy.set(false); }
  }

  async remove(task: FocusTask): Promise<void> {
    if (this.page() !== 'tasks' || !window.confirm(`Excluir “${task.title}” e todo o seu histórico definitivamente?`)) return;
    this.busy.set(true);
    try {
      await firstValueFrom(this.api.delete(task.id));
      this.closePanel();
      this.notice.set('Tarefa excluída definitivamente.');
      await this.refresh();
    } catch (error) { this.showError(error); }
    finally { this.busy.set(false); }
  }

  dismissNotice(): void { this.notice.set(''); }

  private showError(error: unknown): void {
    let message = 'Não foi possível concluir a operação. Confira se a API está em execução.';
    if (error instanceof HttpErrorResponse) {
      message = error.error?.detail || error.error?.title || message;
    }
    this.error.set(message);
  }

  priorityLabel(priority: Priority): string {
    return { high: 'Alta', medium: 'Média', low: 'Baixa' }[priority];
  }

  markerLabel(marker: string): string {
    return { overdue: 'Prazo vencido', dueToday: 'Vence hoje', dueSoon: 'Prazo próximo', replan: 'Replanejar' }[marker] ?? marker;
  }

  dateLabel(date: string | null): string {
    if (!date) return 'Sem data';
    const [year, month, day] = date.split('-');
    return `${day}/${month}/${year}`;
  }

  momentLabel(value: string): string {
    return new Intl.DateTimeFormat('pt-BR', {
      timeZone: 'America/Sao_Paulo', dateStyle: 'short', timeStyle: 'short'
    }).format(new Date(value));
  }

  durationLabel(minutes: number | null): string {
    if (minutes === null) return 'Sem estimativa';
    const hours = Math.floor(minutes / 60);
    const rest = minutes % 60;
    return hours ? `${hours}h${rest ? ` ${rest}min` : ''}` : `${rest}min`;
  }

  eventLabel(event: TaskEvent): string {
    return {
      created: 'Tarefa criada', completed: 'Tarefa concluída', reopened: 'Tarefa reaberta',
      archived: 'Tarefa arquivada', restored: 'Tarefa restaurada', deadlineChanged: 'Prazo alterado'
    }[event.type] ?? event.type;
  }
}
