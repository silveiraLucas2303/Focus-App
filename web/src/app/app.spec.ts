import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { App } from './app';
import { ApiService } from './api.service';
import { TodayResult } from './models';

const emptyToday: TodayResult = {
  date: '2026-11-26', forToday: [], completed: [], pending: [], upcoming: [],
  completedCount: 0, totalCount: 0, percent: null, estimatedMinutesRemaining: 0, withoutEstimate: 0
};

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [{ provide: ApiService, useValue: { today: () => of(emptyToday), list: () => of([]) } }],
    })
      .compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('shows the empty daily plan and can open the creation form', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Não há tarefas para hoje');
    fixture.componentInstance.openCreate();
    fixture.detectChanges();
    expect(compiled.querySelector('input[name="title"]')).toBeTruthy();
  });
});
