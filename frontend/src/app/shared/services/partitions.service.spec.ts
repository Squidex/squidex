/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { provideHttpClient, withInterceptorsFromDi, withXhr } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { inject, TestBed } from '@angular/core/testing';
import { ApiUrlConfig, PartitionsService, Resource, Versioned, VersionTag } from '@app/shared/internal';
import { AddAppPartitionDto, AppPartitionDimensionDto, AppPartitionDto, AppPartitionsDto, AppPartitionValueDto, ResourceLinkDto, UpdateAppPartitionDto } from '../model';

describe('PartitionsService', () => {
    const version = new VersionTag('1');

    beforeEach(() => {
        TestBed.configureTestingModule({
            imports: [],
            providers: [
                provideHttpClient(withXhr(), withInterceptorsFromDi()),
                provideHttpClientTesting(),
                PartitionsService,
                {
                    provide: ApiUrlConfig,
                    useValue: new ApiUrlConfig('http://service/p/'),
                },
            ],
        });
    });

    afterEach(inject(
        [HttpTestingController],
        (httpMock: HttpTestingController) => {
            httpMock.verify();
        },
    ));

    it('should make a get request to get app partitions', inject(
        [PartitionsService, HttpTestingController],
        (
            partitionsService: PartitionsService,
            httpMock: HttpTestingController,
        ) => {
            let partitions: Versioned<AppPartitionsDto>;
            partitionsService.getPartitions('my-app').subscribe((result) => {
                partitions = result;
            });

            const req = httpMock.expectOne(
                'http://service/p/api/apps/my-app/partitions',
            );

            expect(req.request.method).toEqual('GET');
            expect(req.request.headers.get('If-Match')).toBeNull();

            req.flush(partitionsResponse('1', '2'), {
                headers: {
                    etag: '2',
                },
            });

            expect(partitions!).toEqual({
                payload: createPartitions('1', '2'),
                version: new VersionTag('2'),
            });
        },
    ));

    it('should make a post request to add a partition', inject(
        [PartitionsService, HttpTestingController],
        (
            partitionsService: PartitionsService,
            httpMock: HttpTestingController,
        ) => {
            const dto = new AddAppPartitionDto({ key: 'regional', name: 'Regional' });

            let partitions: Versioned<AppPartitionsDto>;
            partitionsService
                .postPartition('my-app', dto, version)
                .subscribe((result) => {
                    partitions = result;
                });

            const req = httpMock.expectOne(
                'http://service/p/api/apps/my-app/partitions',
            );

            expect(req.request.method).toEqual('POST');
            expect(req.request.headers.get('If-Match')).toEqual(version.value);
            expect(req.request.body).toEqual({ key: 'regional', name: 'Regional' });

            req.flush(partitionsResponse('1', '2'), {
                headers: {
                    etag: '2',
                },
            });

            expect(partitions!).toEqual({
                payload: createPartitions('1', '2'),
                version: new VersionTag('2'),
            });
        },
    ));

    it('should make a put request to update a partition', inject(
        [PartitionsService, HttpTestingController],
        (
            partitionsService: PartitionsService,
            httpMock: HttpTestingController,
        ) => {
            const dto = new UpdateAppPartitionDto({ name: 'Regional', dimensions: [] });

            const resource: Resource = {
                _links: {
                    update: {
                        method: 'PUT',
                        href: '/api/apps/my-app/partitions/regional',
                    },
                },
            };

            let partitions: Versioned<AppPartitionsDto>;
            partitionsService
                .putPartition('my-app', resource, dto, version)
                .subscribe((result) => {
                    partitions = result;
                });

            const req = httpMock.expectOne(
                'http://service/p/api/apps/my-app/partitions/regional',
            );

            expect(req.request.method).toEqual('PUT');
            expect(req.request.headers.get('If-Match')).toEqual(version.value);

            req.flush(partitionsResponse('1', '2'), {
                headers: {
                    etag: '2',
                },
            });

            expect(partitions!).toEqual({
                payload: createPartitions('1', '2'),
                version: new VersionTag('2'),
            });
        },
    ));

    it('should make a delete request to delete a partition', inject(
        [PartitionsService, HttpTestingController],
        (
            partitionsService: PartitionsService,
            httpMock: HttpTestingController,
        ) => {
            const resource: Resource = {
                _links: {
                    delete: {
                        method: 'DELETE',
                        href: '/api/apps/my-app/partitions/regional',
                    },
                },
            };

            let partitions: Versioned<AppPartitionsDto>;
            partitionsService
                .deletePartition('my-app', resource, version)
                .subscribe((result) => {
                    partitions = result;
                });

            const req = httpMock.expectOne(
                'http://service/p/api/apps/my-app/partitions/regional',
            );

            expect(req.request.method).toEqual('DELETE');
            expect(req.request.headers.get('If-Match')).toEqual(version.value);

            req.flush(partitionsResponse('1', '2'), {
                headers: {
                    etag: '2',
                },
            });

            expect(partitions!).toEqual({
                payload: createPartitions('1', '2'),
                version: new VersionTag('2'),
            });
        },
    ));

    function partitionsResponse(...keys: string[]) {
        return {
            items: keys.map(partitionResponse),
            _links: {
                create: { method: 'POST', href: '/partitions' },
            },
        };
    }

    function partitionResponse(key: string) {
        return {
            key: `key_${key}`,
            name: `name_${key}`,
            dimensions: [{
                key: 'language',
                isLanguage: true,
                values: [],
            }, {
                key: `dimension_${key}`,
                name: `Dimension ${key}`,
                isLanguage: false,
                values: [{
                    key: `value_${key}`,
                    isMaster: false,
                    name: `Value ${key}`,
                }],
            }],
            _links: {
                update: { method: 'PUT', href: `/partitions/${key}` },
            },
        };
    }
});

export function createPartitions(...keys: ReadonlyArray<string>) {
    return new AppPartitionsDto({
        items: keys.map(createPartition),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/partitions' }),
        },
    });
}

export function createPartition(key: string) {
    return new AppPartitionDto({
        key: `key_${key}`,
        name: `name_${key}`,
        dimensions: [
            new AppPartitionDimensionDto({
                key: 'language',
                isLanguage: true,
                values: [],
            }),
            new AppPartitionDimensionDto({
                key: `dimension_${key}`,
                name: `Dimension ${key}`,
                isLanguage: false,
                values: [
                    new AppPartitionValueDto({ key: `value_${key}`, name: `Value ${key}`, isMaster: false }),
                ],
            }),
        ],
        _links: {
            update: new ResourceLinkDto({ method: 'PUT', href: `/partitions/${key}` }),
        },
    });
}
