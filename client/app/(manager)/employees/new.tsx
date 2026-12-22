import { useMutation, useQueryClient } from '@tanstack/react-query';
import { router } from 'expo-router';

import { api, errorMessage, isApiError } from '@/api';
import { EmployeeForm, type EmployeeFormValues } from '@/components/EmployeeForm';
import { Card, Screen } from '@/components/ui';

function describeError(error: unknown): string | null {
  if (!error) {
    return null;
  }
  if (isApiError(error) && error.code === 'CODE_EXISTS') {
    return 'Bu kodla kayıtlı bir çalışan var. Başka bir kod seç.';
  }
  return errorMessage(error);
}

export default function NewEmployeeScreen() {
  const queryClient = useQueryClient();
  const create = useMutation({
    mutationFn: (values: EmployeeFormValues) =>
      api.createEmployee({
        code: values.code,
        fullName: values.fullName,
        password: values.password,
        role: values.role,
        duties: values.duties,
        cycleStart: values.cycleStart,
      }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['employees'] });
      router.back();
    },
  });

  const error = create.error;

  return (
    <Screen>
      <Card className="p-5">
        <EmployeeForm
          submitLabel="Çalışanı kaydet"
          submitting={create.isPending}
          serverError={describeError(error)}
          serverFields={isApiError(error) ? error.fields : undefined}
          onSubmit={(values) => create.mutate(values)}
        />
      </Card>
    </Screen>
  );
}
