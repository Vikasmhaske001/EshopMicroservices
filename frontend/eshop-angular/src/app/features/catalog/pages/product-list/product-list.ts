import { Component, computed, effect, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of, switchMap, tap } from 'rxjs';

import { Product } from '@core/models/product.model';
import { BasketService } from '@core/services/basket.service';
import { CatalogService } from '@core/services/catalog.service';
import { CatalogLookupService } from '@core/services/catalog-lookup.service';
import { CatalogSearchService } from '@core/services/catalog-search.service';
import { ProductCard } from '@features/catalog/components/product-card/product-card';
import { PaginationControl } from '@shared/components/pagination-control/pagination-control';

import { ProductListQuery, readQuery, SortBy, SortDirection, toApiParams, toUrlParams } from './product-list.query';

const PAGE_SIZE = 9;
const SKELETON_COUNT = 8;

@Component({
  selector: 'app-product-list',
  imports: [ProductCard, PaginationControl],
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss',
})
export class ProductList {
  // Services
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly catalogService = inject(CatalogService);
  private readonly catalogSearch = inject(CatalogSearchService);
  private readonly basketService = inject(BasketService);
  protected readonly lookup = inject(CatalogLookupService);

  // Filters (the search term is shared with the header search box)
  protected readonly searchTerm = this.catalogSearch.term;
  protected readonly page = signal(1);
  protected readonly category = signal<string | undefined>(undefined);
  protected readonly sortBy = signal<SortBy>('name');
  protected readonly sortDirection = signal<SortDirection>('asc');

  // Screen state
  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly addingId = signal<string | null>(null);
  protected readonly skeletons = Array.from({ length: SKELETON_COUNT }, (_, i) => i);
  private readonly reloadTick = signal(0);

  // Derived values
  protected readonly sortOption = computed(() => `${this.sortBy()}-${this.sortDirection()}`);
  protected readonly hasFilters = computed(() => !!this.category() || this.searchTerm() !== '');

  /** productId -> quantity already in the basket, for the "In basket" state on cards. */
  protected readonly basketQuantities = computed(
    () => new Map((this.basketService.cart()?.items ?? []).map((item) => [item.productId, item.quantity]))
  );

  private readonly query = computed<ProductListQuery>(() => ({
    page: this.page(),
    category: this.category(),
    search: this.searchTerm(),
    sortBy: this.sortBy(),
    sortDirection: this.sortDirection(),
  }));

  // Data: reloads whenever the filters change or retry() is clicked.
  protected readonly result = toSignal(
    toObservable(computed(() => ({ query: this.query(), tick: this.reloadTick() }))).pipe(
      tap(() => {
        this.loading.set(true);
        this.failed.set(false);
      }),
      switchMap(({ query }) =>
        this.catalogService.getProducts(toApiParams(query, PAGE_SIZE)).pipe(
          catchError(() => {
            this.failed.set(true);
            return of(null);
          }),
          finalize(() => this.loading.set(false))
        )
      )
    ),
    { initialValue: null }
  );

  constructor() {
    this.applyQueryFromUrl();

    // A new search term is a new filter, so start again from page 1.
    effect(() => {
      this.searchTerm();
      this.page.set(1);
    });

    // Keep the URL in step with the filters, so the list can be bookmarked or refreshed.
    effect(() => {
      this.router.navigate([], { relativeTo: this.route, queryParams: toUrlParams(this.query()), replaceUrl: true });
    });
  }

  onCategoryChange(value: string): void {
    this.category.set(value || undefined);
    this.page.set(1);
  }

  onSortChange(value: string): void {
    const [sortBy, sortDirection] = value.split('-') as [SortBy, SortDirection];
    this.sortBy.set(sortBy);
    this.sortDirection.set(sortDirection);
    this.page.set(1);
  }

  onPageChange(page: number): void {
    this.page.set(page);
  }

  clearFilters(): void {
    this.category.set(undefined);
    this.catalogSearch.clear();
    this.page.set(1);
  }

  retry(): void {
    this.reloadTick.update((tick) => tick + 1);
  }

  addToBasket(product: Product): void {
    this.addingId.set(product.id);
    this.basketService.addItem(product, 1).subscribe({
      next: () => this.addingId.set(null),
      error: () => this.addingId.set(null),
    });
  }

  private applyQueryFromUrl(): void {
    const query = readQuery(this.route.snapshot.queryParamMap);
    if (query.page) this.page.set(query.page);
    if (query.category) this.category.set(query.category);
    // Only an explicit ?search= overrides the shared term: arriving from the header search (which
    // sets the term first) must not be wiped by a URL without one.
    if (query.search) this.catalogSearch.set(query.search);
    if (query.sortBy) this.sortBy.set(query.sortBy);
    if (query.sortDirection) this.sortDirection.set(query.sortDirection);
  }
}
