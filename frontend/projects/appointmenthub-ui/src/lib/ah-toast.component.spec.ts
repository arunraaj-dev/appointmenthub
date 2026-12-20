import { TestBed } from '@angular/core/testing';
import { AhToastComponent } from './ah-toast.component';

describe('AhToastComponent', () => {
  it('shows and dismisses an error toast accessibly', async () => {
    await TestBed.configureTestingModule({
      imports: [AhToastComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(AhToastComponent);
    const dismissed = vi.fn();
    fixture.componentInstance.dismissed.subscribe(dismissed);
    fixture.componentRef.setInput('message', 'Business hours overlap.');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'Business hours overlap.',
    );

    fixture.nativeElement.querySelector('button').click();
    expect(dismissed).toHaveBeenCalledOnce();
  });
});
