import { AfterViewInit, Component, Input, ViewChild } from '@angular/core';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';

export interface AhDataTableColumn<T extends object> {
  key: string;
  header: string;
  value: (row: T) => string | number;
  sortValue?: (row: T) => string | number;
  sortable?: boolean;
}

@Component({
  selector: 'ah-data-table',
  standalone: true,
  imports: [MatPaginatorModule, MatSortModule, MatTableModule],
  template: `
    <div class="ah-table-wrap">
      <table mat-table [dataSource]="dataSource" matSort>
        @for (column of columns; track column.key) {
          <ng-container [matColumnDef]="column.key">
            <th
              mat-header-cell
              *matHeaderCellDef
              [mat-sort-header]="column.key"
              [disabled]="column.sortable === false"
            >
              {{ column.header }}
            </th>
            <td mat-cell *matCellDef="let row">{{ column.value(row) }}</td>
          </ng-container>
        }

        <tr mat-header-row *matHeaderRowDef="columnKeys"></tr>
        <tr mat-row *matRowDef="let row; columns: columnKeys"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell ah-table-empty" [attr.colspan]="columnKeys.length">
            {{ emptyMessage }}
          </td>
        </tr>
      </table>
      <mat-paginator
        [pageSize]="pageSize"
        [pageSizeOptions]="pageSizeOptions"
        showFirstLastButtons
      />
    </div>
  `,
  styles: `
    .ah-table-wrap {
      overflow: hidden;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 14px;
      background: var(--mat-sys-surface);
    }

    table {
      width: 100%;
    }

    .ah-table-empty {
      padding: 2rem;
      color: var(--mat-sys-on-surface-variant);
      text-align: center;
    }

    @media (max-width: 700px) {
      .ah-table-wrap {
        overflow-x: auto;
      }

      table {
        min-width: 620px;
      }
    }
  `,
})
export class AhDataTableComponent<T extends object> implements AfterViewInit {
  @Input() columns: readonly AhDataTableColumn<T>[] = [];
  @Input() pageSize = 10;
  @Input() pageSizeOptions: number[] = [5, 10, 25];
  @Input() emptyMessage = 'No records to display.';

  @Input()
  set rows(value: readonly T[]) {
    this.dataSource.data = [...value];
  }

  readonly dataSource = new MatTableDataSource<T>([]);

  @ViewChild(MatSort) private sort?: MatSort;
  @ViewChild(MatPaginator) private paginator?: MatPaginator;

  constructor() {
    this.dataSource.sortingDataAccessor = (row, key) => {
      const column = this.columns.find((candidate) => candidate.key === key);
      return column?.sortValue?.(row) ?? column?.value(row) ?? '';
    };
  }

  get columnKeys(): string[] {
    return this.columns.map((column) => column.key);
  }

  ngAfterViewInit(): void {
    if (this.sort) {
      this.dataSource.sort = this.sort;
    }
    if (this.paginator) {
      this.dataSource.paginator = this.paginator;
    }
  }
}
