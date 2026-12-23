import { useQuery } from '@tanstack/react-query';
import { router } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, type MyRequest } from '@/api';
import { QueryView } from '@/components/QueryView';
import { RequestCard } from '@/components/RequestCard';
import { Button, EmptyState, Screen, Segmented } from '@/components/ui';
import { useWide } from '@/lib/useWide';

type Filter = 'all' | 'pending' | 'decided';

function matches(request: MyRequest, filter: Filter): boolean {
  if (filter === 'pending') return request.status === 'Pending';
  if (filter === 'decided') return request.status !== 'Pending';
  return true;
}

export default function MyRequestsScreen() {
  const wide = useWide();
  const [filter, setFilter] = useState<Filter>('all');
  const requests = useQuery({ queryKey: ['me', 'requests'], queryFn: () => api.getMyRequests() });

  return (
    <Screen wide refreshing={requests.isRefetching} onRefresh={() => void requests.refetch()}>
      <View className={wide ? 'flex-row items-center justify-between' : 'gap-3'}>
        <Segmented
          value={filter}
          onChange={setFilter}
          options={[
            { value: 'all', label: 'Tümü' },
            { value: 'pending', label: 'Beklemede' },
            { value: 'decided', label: 'Sonuçlanan' },
          ]}
        />
        <Button label="İzin iste" onPress={() => router.push('/(employee)/requests/leave')} />
      </View>
      <QueryView
        query={requests}
        isEmpty={(list) => list.filter((request) => matches(request, filter)).length === 0}
        empty={
          <EmptyState
            title={filter === 'all' ? 'Henüz talebin yok' : 'Bu grupta talep yok'}
            description="İzin veya takas istediğinde durumunu burada izlersin."
          />
        }
      >
        {(list) => (
          <View className="gap-4">
            {list
              .filter((request) => matches(request, filter))
              .map((request) => (
                <RequestCard key={request.id} request={request} />
              ))}
          </View>
        )}
      </QueryView>
    </Screen>
  );
}
