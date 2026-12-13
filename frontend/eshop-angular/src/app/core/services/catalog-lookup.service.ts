import { computed, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, of } from 'rxjs';

import { PaginatedResult } from '@core/models/paginated-result.model';
import { Product } from '@core/models/product.model';

import { CatalogService } from './catalog.service';

export interface CategoryStat {
  name: string;
  count: number;
}

// The backend's maximum page size: the only way to see the whole (small) catalog in one call today.
const WHOLE_CATALOG_PAGE_SIZE = 50;
const EMPTY_RESULT: PaginatedResult<Product> = { pageIndex: 1, pageSize: 0, count: 0, totalPages: 0, data: [] };

/** One cached load of the whole catalog, for the facts several screens need:
 *  - basket and order lines store only a product id and name, so they look up the category and
 *    picture here;
 *  - the product list shows category chips with counts.
 *  Loaded once per app session instead of once per screen. */
@Injectable({ providedIn: 'root' })
export class CatalogLookupService {
  private readonly catalogService = inject(CatalogService);

  private readonly catalog = toSignal(
    this.catalogService
      .getProducts({ pageNumber: 1, pageSize: WHOLE_CATALOG_PAGE_SIZE })
      .pipe(catchError(() => of(EMPTY_RESULT))),
    { initialValue: EMPTY_RESULT }
  );

  /** productId -> first category name. Empty until loaded, and stays empty if the catalog fails. */
  readonly categoryById = computed(
    () => new Map(this.catalog().data.map((p) => [p.id, p.categories[0] ?? ''] as [string, string]))
  );

  /** productId -> stored picture file name. */
  readonly imageFileById = computed(
    () => new Map(this.catalog().data.map((p) => [p.id, p.imageFile ?? ''] as [string, string]))
  );

  /** Total number of products in the catalog. */
  readonly totalProducts = computed(() => this.catalog().count);

  /** Every category with how many products are in it, A-Z. */
  readonly categories = computed<CategoryStat[]>(() => {
    const counts = new Map<string, number>();
    for (const product of this.catalog().data) {
      for (const name of product.categories) {
        counts.set(name, (counts.get(name) ?? 0) + 1);
      }
    }
    return [...counts.entries()]
      .map(([name, count]) => ({ name, count }))
      .sort((a, b) => a.name.localeCompare(b.name));
  });
}
