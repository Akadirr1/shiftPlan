import type { UseQueryResult } from '@tanstack/react-query';
import type { ReactNode } from 'react';

import { errorMessage } from '@/api';
import { ErrorState, LoadingState } from './ui';

// Bütün ekranlarda yükleniyor, hata, boş ve dolu durumları aynı yapıyla gösterilir.
export function QueryView<T>({
  query,
  isEmpty,
  empty,
  children,
}: {
  query: UseQueryResult<T>;
  isEmpty?: (data: T) => boolean;
  empty?: ReactNode;
  children: (data: T) => ReactNode;
}) {
  if (query.isPending) {
    return <LoadingState />;
  }
  if (query.isError) {
    return <ErrorState message={errorMessage(query.error)} onRetry={() => void query.refetch()} />;
  }
  if (isEmpty && isEmpty(query.data) && empty) {
    return <>{empty}</>;
  }
  return <>{children(query.data)}</>;
}
