import { api } from './api';
import { CreateReportDto } from '@/types';

export const reportService = {
  // Report another user's behaviour; administrators get an email and see it in /admin/reports
  async create(dto: CreateReportDto): Promise<void> {
    await api.post('/Reports', dto);
  },
};
