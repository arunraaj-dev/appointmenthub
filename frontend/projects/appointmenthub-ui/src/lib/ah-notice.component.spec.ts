import { TestBed } from '@angular/core/testing';
import { AhNoticeComponent } from './ah-notice.component';

describe('AhNoticeComponent', () => {
  it('announces errors with an alert role and renders its message', async () => {
    await TestBed.configureTestingModule({
      imports: [AhNoticeComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(AhNoticeComponent);
    fixture.componentRef.setInput('kind', 'error');
    fixture.componentRef.setInput('title', 'Booking failed');
    fixture.detectChanges();

    const notice = fixture.nativeElement.querySelector('[role="alert"]') as HTMLElement;
    expect(notice.textContent).toContain('Booking failed');
  });
});
