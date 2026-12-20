import { TestBed } from '@angular/core/testing';
import { AhSkeletonComponent } from './ah-skeleton.component';

describe('AhSkeletonComponent', () => {
  it('renders an accessible, configurable table placeholder', async () => {
    await TestBed.configureTestingModule({
      imports: [AhSkeletonComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(AhSkeletonComponent);
    fixture.componentRef.setInput('variant', 'table');
    fixture.componentRef.setInput('label', 'Loading appointments');
    fixture.componentRef.setInput('rows', 3);
    fixture.componentRef.setInput('columns', 5);
    fixture.detectChanges();

    const skeleton = fixture.nativeElement.querySelector('[role="status"]') as HTMLElement;
    expect(skeleton.getAttribute('aria-label')).toBe('Loading appointments');
    expect(skeleton.querySelectorAll('.table-row')).toHaveLength(4);
    expect(skeleton.querySelector('.table-row')?.children).toHaveLength(5);
  });
});
