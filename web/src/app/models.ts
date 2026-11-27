export type Priority = 'low' | 'medium' | 'high';
export type TaskStatus = 'pending' | 'completed';

export interface FocusTask {
  id: string;
  title: string;
  description: string | null;
  plannedDate: string | null;
  deadline: string | null;
  priority: Priority;
  durationMinutes: number | null;
  status: TaskStatus;
  archived: boolean;
  createdAt: string;
  completedAt: string | null;
}

export interface TaskEvent {
  id: string;
  taskId: string;
  type: string;
  occurredAt: string;
  previousDeadline: string | null;
  newDeadline: string | null;
}

export interface TaskDetails {
  task: FocusTask;
  events: TaskEvent[];
}

export interface TaskInput {
  title: string;
  description: string;
  plannedDate: string | null;
  deadline: string | null;
  priority: Priority;
  durationMinutes: number | null;
}

export interface TodayItem {
  task: FocusTask;
  markers: string[];
}

export interface TodayResult {
  date: string;
  forToday: TodayItem[];
  completed: TodayItem[];
  pending: TodayItem[];
  upcoming: TodayItem[];
  completedCount: number;
  totalCount: number;
  percent: number | null;
  estimatedMinutesRemaining: number;
  withoutEstimate: number;
}

export interface TaskFilters {
  status: 'all' | TaskStatus;
  priority: 'all' | Priority;
  archived: boolean;
  dateField: 'plannedDate' | 'deadline';
  from: string;
  to: string;
}
